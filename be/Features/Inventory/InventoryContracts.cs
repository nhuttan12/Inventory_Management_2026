namespace be.Features.Inventory;

public sealed record ProductDto(Guid Id, string Sku, string Name, string Unit, decimal MinStock, bool IsActive);
public sealed record StockDto(Guid LotProductId, Guid ProductId, string Sku, string ProductName, string LotCode, decimal Quantity, string Unit, DateOnly? ExpiryDate);
public sealed record LotProductDto(Guid Id, Guid ProductId, string Sku, string Name, decimal ReceivedQuantity, string Unit, DateOnly? ExpiryDate);
public sealed record ReceiptLotDto(Guid Id, string LotCode, List<LotProductDto> Products);
public sealed record ReceiptBatchDto(Guid Id, int BatchNo, DateOnly ReceivedDate, string Status, List<ReceiptLotDto> Lots);
public sealed record ReceiptDto(Guid Id, string ReceiptNo, string Status, string? SupplierName, DateOnly ReceiptDate, List<ReceiptBatchDto> Batches);

public interface IInventoryReader
{
    Task<IReadOnlyList<ProductDto>> GetProductsAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<StockDto>> GetStockAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<ReceiptDto>> GetReceiptsAsync(CancellationToken cancellationToken);
}
