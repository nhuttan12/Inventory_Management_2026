using be.Features.Inventory;
using Microsoft.Data.SqlClient;

namespace be.Infrastructure.Persistence;

public sealed class SqlInventoryReader(IStoredProcedureExecutor procedures) : IInventoryReader
{
    public Task<IReadOnlyList<ProductDto>> GetProductsAsync(CancellationToken ct) => procedures.QueryAsync<IReadOnlyList<ProductDto>>("dbo.usp_InventoryProducts_List", null, async (reader, token) =>
    {
        var result = new List<ProductDto>();
        while (await reader.ReadAsync(token)) result.Add(new(reader.GetGuid(0), reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.GetDecimal(4), reader.GetBoolean(5)));
        return result;
    }, ct);

    public Task<IReadOnlyList<StockDto>> GetStockAsync(CancellationToken ct) => procedures.QueryAsync<IReadOnlyList<StockDto>>("dbo.usp_InventoryStock_List", null, async (reader, token) =>
    {
        var result = new List<StockDto>();
        while (await reader.ReadAsync(token)) result.Add(new(reader.GetGuid(0), reader.GetGuid(1), reader.GetString(2), reader.GetString(3), reader.GetString(4), reader.GetDecimal(5), reader.GetString(6), reader.IsDBNull(7) ? null : DateOnly.FromDateTime(reader.GetDateTime(7))));
        return result;
    }, ct);

    public Task<IReadOnlyList<ReceiptDto>> GetReceiptsAsync(CancellationToken ct) => procedures.QueryAsync<IReadOnlyList<ReceiptDto>>("dbo.usp_InventoryReceipts_List", null, async (reader, token) =>
    {
        var receipts = new Dictionary<Guid, ReceiptDto>();
        var batches = new Dictionary<Guid, ReceiptBatchDto>();
        var lots = new Dictionary<Guid, ReceiptLotDto>();
        while (await reader.ReadAsync(token))
        {
            var receiptId = reader.GetGuid(0);
            if (!receipts.TryGetValue(receiptId, out var receipt))
            {
                receipt = new(receiptId, reader.GetString(1), reader.GetString(2), reader.IsDBNull(3) ? null : reader.GetString(3), DateOnly.FromDateTime(reader.GetDateTime(4)), []);
                receipts.Add(receiptId, receipt);
            }
            if (reader.IsDBNull(5)) continue;
            var batchId = reader.GetGuid(5);
            if (!batches.TryGetValue(batchId, out var batch))
            {
                batch = new(batchId, reader.GetInt32(6), DateOnly.FromDateTime(reader.GetDateTime(7)), reader.GetString(8), []);
                batches.Add(batchId, batch); receipt.Batches.Add(batch);
            }
            if (reader.IsDBNull(9)) continue;
            var lotId = reader.GetGuid(9);
            if (!lots.TryGetValue(lotId, out var lot))
            {
                lot = new(lotId, reader.GetString(10), []);
                lots.Add(lotId, lot); batch.Lots.Add(lot);
            }
            if (!reader.IsDBNull(11)) lot.Products.Add(new(reader.GetGuid(11), reader.GetGuid(12), reader.GetString(13), reader.GetString(14), reader.GetDecimal(15), reader.GetString(16), reader.IsDBNull(17) ? null : DateOnly.FromDateTime(reader.GetDateTime(17))));
        }
        return receipts.Values.ToList();
    }, ct);
}
