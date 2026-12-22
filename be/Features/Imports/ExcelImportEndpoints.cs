using System.Data;
using System.Globalization;
using System.IO.Compression;
using System.Security.Claims;
using be.Features.Inventory;
using be.Features.Sales;
using be.Infrastructure.Persistence;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Data.SqlClient;

namespace be.Features.Imports;

public sealed record ImportRow(int Row, string LotCode, string Sku, decimal Quantity, string Unit, DateOnly? ExpiryDate);
public sealed record ImportError(int Row, string Column, string Message);
public sealed record ImportPreview(List<ImportRow> Rows, List<ImportError> Errors);
public sealed record ConfirmExcelImport(Guid ReceiptId, int BatchNo, DateOnly ReceivedDate, List<ImportRow> Rows);

public static class ExcelImportEndpoints
{
    private static readonly string[] Headers = ["Mã lô", "SKU", "Số lượng", "Đơn vị", "Hạn sử dụng (yyyy-MM-dd)"];
    public static IEndpointRouteBuilder MapExcelImport(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/inventory/imports").WithTags("Imports").RequireAuthorization();
        group.MapGet("/template", async Task<IResult> (HttpContext context, IStoredProcedureExecutor db, CancellationToken ct) =>
        {
            if (!await SalesEndpoints.HasPermission(context, db, "inventory.write", ct)) return Results.Forbid();
            using var workbook = new XLWorkbook(); var sheet = workbook.AddWorksheet("NhapKho");
            for (var i = 0; i < Headers.Length; i++) sheet.Cell(1, i + 1).Value = Headers[i];
            sheet.Row(1).Style.Font.Bold = true; sheet.Columns(1, Headers.Length).Width = 25;
            using var stream = new MemoryStream(); workbook.SaveAs(stream);
            return Results.File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Mau_nhap_kho.xlsx");
        }).WithName("GetImportTemplate");
        group.MapPost("/preview", async Task<IResult> (HttpContext context, IInventoryReader reader, IStoredProcedureExecutor db, CancellationToken ct) =>
        {
            if (context.Request.Headers["X-Requested-With"] != "XMLHttpRequest") return Results.BadRequest();
            if (!await SalesEndpoints.HasPermission(context, db, "inventory.write", ct)) return Results.Forbid();
            if (!context.Request.HasFormContentType || context.Request.ContentLength is null or > 3_200_000) return Results.BadRequest(new { title = "Chọn file Excel tối đa 3 MB." });
            var form = await context.Request.ReadFormAsync(ct); var file = form.Files.GetFile("file");
            if (file is null || file.Length is <= 0 or > 3_000_000 || !string.Equals(Path.GetExtension(file.FileName), ".xlsx", StringComparison.OrdinalIgnoreCase)) return Results.BadRequest(new { title = "Chỉ hỗ trợ file .xlsx tối đa 3 MB." });
            try {
                using var memory = new MemoryStream(); await file.CopyToAsync(memory, ct); memory.Position = 0;
                using (var zip = new ZipArchive(memory, ZipArchiveMode.Read, leaveOpen: true)) { if (zip.Entries.Count > 300 || zip.Entries.Sum(e => e.Length) > 20_000_000 || zip.Entries.Any(e => e.FullName.Contains("vbaProject", StringComparison.OrdinalIgnoreCase))) return Results.BadRequest(new { title = "File Excel không hợp lệ hoặc quá lớn." }); }
                memory.Position = 0; using var workbook = new XLWorkbook(memory);
                if (!workbook.TryGetWorksheet("NhapKho", out var sheet)) return Results.BadRequest(new { title = "Không tìm thấy sheet NhapKho." });
                for (var i = 0; i < Headers.Length; i++) if (sheet.Cell(1, i + 1).GetString().Trim() != Headers[i]) return Results.BadRequest(new { title = "Cột mẫu không hợp lệ. Hãy dùng file mẫu." });
                var last = sheet.LastRowUsed()?.RowNumber() ?? 1; if (last > 501) return Results.BadRequest(new { title = "Tối đa 500 dòng." });
                var rows = new List<ImportRow>(); var errors = new List<ImportError>();
                for (var line = 2; line <= last; line++) {
                    if (sheet.Row(line).Cells(1, 5).All(c => c.IsEmpty())) continue;
                    if (sheet.Row(line).Cells(1, 5).Any(c => c.HasFormula)) { errors.Add(new(line, "Công thức", "Không hỗ trợ công thức trong file.")); continue; }
                    var lot = sheet.Cell(line, 1).GetString().Trim(); var sku = sheet.Cell(line, 2).GetString().Trim(); var unit = sheet.Cell(line, 4).GetString().Trim();
                    var raw = sheet.Cell(line, 3).GetString().Trim();
                    if (!decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out var qty)) qty = 0;
                    DateOnly? expiry = null; var date = sheet.Cell(line, 5); var dateText = date.GetString().Trim();
                    if (!string.IsNullOrWhiteSpace(dateText)) { if (date.TryGetValue<DateTime>(out var parsed)) expiry = DateOnly.FromDateTime(parsed); else if (DateOnly.TryParseExact(dateText, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate)) expiry = parsedDate; else errors.Add(new(line, Headers[4], "Ngày phải có dạng yyyy-MM-dd.")); }
                    rows.Add(new(line, lot, sku, qty, unit, expiry));
                }
                var products = await reader.GetProductsAsync(ct); errors.AddRange(Validate(rows, products));
                return Results.Ok(new ImportPreview(rows, errors));
            } catch (Exception ex) when (ex is InvalidDataException or ArgumentException or IOException) { return Results.BadRequest(new { title = "Không thể đọc file Excel." }); }
        }).WithName("PreviewExcelImport").DisableAntiforgery();
        group.MapPost("/confirm", async Task<IResult> (ConfirmExcelImport input, HttpContext context, IInventoryReader reader, IStoredProcedureExecutor db, CancellationToken ct) =>
        {
            if (context.Request.Headers["X-Requested-With"] != "XMLHttpRequest") return Results.BadRequest();
            if (!await SalesEndpoints.HasPermission(context, db, "inventory.write", ct)) return Results.Forbid();
            if (!Guid.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId) || input.ReceiptId == Guid.Empty || input.BatchNo <= 0 || input.ReceivedDate == default || input.Rows is null || input.Rows.Count is < 1 or > 500) return Results.BadRequest();
            var products = await reader.GetProductsAsync(ct); var errors = Validate(input.Rows, products); if (errors.Count > 0) return Results.BadRequest(new ImportPreview(input.Rows, errors));
            try {
                await using var conn = await db.OpenConnectionAsync(ct); await using var tx = (SqlTransaction)await conn.BeginTransactionAsync(IsolationLevel.Serializable, ct);
                await using (var check = db.CreateCommand("dbo.usp_ReceiptBatch_Check", conn, tx)) { check.Parameters.AddWithValue("@receipt", input.ReceiptId); check.Parameters.AddWithValue("@user", userId); if ((int)(await check.ExecuteScalarAsync(ct))! == 0) return Results.BadRequest(new { title = "Phiếu không mở hoặc tài khoản không hợp lệ." }); }
                var batchId = Guid.NewGuid(); await using (var batch = db.CreateCommand("dbo.usp_ReceiptBatch_Create", conn, tx)) { batch.Parameters.AddWithValue("@id", batchId); batch.Parameters.AddWithValue("@receipt", input.ReceiptId); batch.Parameters.AddWithValue("@number", input.BatchNo); batch.Parameters.AddWithValue("@date", input.ReceivedDate.ToDateTime(TimeOnly.MinValue)); batch.Parameters.AddWithValue("@user", userId); await batch.ExecuteNonQueryAsync(ct); }
                foreach (var groupRows in input.Rows.GroupBy(r => r.LotCode.Trim(), StringComparer.OrdinalIgnoreCase)) {
                    var lotId = Guid.NewGuid(); await using (var lot = db.CreateCommand("dbo.usp_ReceiptLot_Create", conn, tx)) { lot.Parameters.AddWithValue("@id", lotId); lot.Parameters.AddWithValue("@batch", batchId); lot.Parameters.AddWithValue("@code", groupRows.Key); await lot.ExecuteNonQueryAsync(ct); }
                    foreach (var row in groupRows) { var product = products.Single(p => string.Equals(p.Sku, row.Sku.Trim(), StringComparison.OrdinalIgnoreCase)); await using var item = db.CreateCommand("dbo.usp_LotProduct_Create", conn, tx); item.Parameters.AddWithValue("@id", Guid.NewGuid()); item.Parameters.AddWithValue("@lot", lotId); item.Parameters.AddWithValue("@product", product.Id); var qty = item.Parameters.Add("@qty", SqlDbType.Decimal); qty.Precision = 18; qty.Scale = 3; qty.Value = row.Quantity; item.Parameters.AddWithValue("@unit", product.Unit); item.Parameters.AddWithValue("@manufactured", DBNull.Value); item.Parameters.AddWithValue("@expiry", row.ExpiryDate.HasValue ? row.ExpiryDate.Value.ToDateTime(TimeOnly.MinValue) : DBNull.Value); if (await item.ExecuteNonQueryAsync(ct) == 0) return Results.Conflict(new { title = "Nguyên liệu đã thay đổi, vui lòng tải lại file." }); }
                }
                await tx.CommitAsync(ct); return Results.Ok(new { id = batchId });
            } catch (SqlException ex) when (ex.Number is 2601 or 2627) { return Results.Conflict(new { title = "Số đợt hoặc lô đã tồn tại." }); }
            catch (Exception ex) when (ex is SqlException or InventoryConfigurationException) { return Results.Problem(statusCode: 503, title: "Không thể lưu đợt nhập."); }
        }).WithName("ConfirmExcelImport");
        return app;
    }
    private static List<ImportError> Validate(List<ImportRow> rows, IReadOnlyList<ProductDto> products) {
        var errors = new List<ImportError>(); if (rows.Count == 0) errors.Add(new(0, "Dữ liệu", "File không có dòng dữ liệu."));
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var row in rows) {
            if (string.IsNullOrWhiteSpace(row.LotCode) || row.LotCode.Trim().Length > 100) errors.Add(new(row.Row, "Mã lô", "Mã lô bắt buộc, tối đa 100 ký tự."));
            var product = products.FirstOrDefault(p => string.Equals(p.Sku, row.Sku?.Trim(), StringComparison.OrdinalIgnoreCase));
            if (product is null || !product.IsActive) errors.Add(new(row.Row, "SKU", "SKU không tồn tại hoặc ngừng hoạt động."));
            else if (!string.Equals(product.Unit, row.Unit?.Trim(), StringComparison.OrdinalIgnoreCase)) errors.Add(new(row.Row, "Đơn vị", "Đơn vị không khớp với nguyên liệu."));
            if (row.Quantity <= 0 || row.Quantity >= 1000000000000000m || decimal.Round(row.Quantity, 3) != row.Quantity) errors.Add(new(row.Row, "Số lượng", "Số lượng phải dương, tối đa 3 chữ số thập phân."));
            if (!seen.Add($"{row.LotCode?.Trim()}\0{row.Sku?.Trim()}")) errors.Add(new(row.Row, "SKU", "SKU bị lặp trong cùng lô."));
        } return errors;
    }
}
