using System;
using System.Collections.Generic;

namespace be.Infrastructure.Persistence.Generated.Models;

public partial class VwInventoryReceipt
{
    public Guid ReceiptId { get; set; }

    public string ReceiptNo { get; set; } = null!;

    public string ReceiptStatus { get; set; } = null!;

    public string? SupplierName { get; set; }

    public DateOnly ReceiptDate { get; set; }

    public Guid? BatchId { get; set; }

    public int? BatchNo { get; set; }

    public DateOnly? ReceivedDate { get; set; }

    public string? BatchStatus { get; set; }

    public Guid? LotId { get; set; }

    public string? LotCode { get; set; }

    public Guid? LotProductId { get; set; }

    public Guid? ProductId { get; set; }

    public string? Sku { get; set; }

    public string? ProductName { get; set; }

    public decimal? ReceivedQuantity { get; set; }

    public string? Unit { get; set; }

    public DateOnly? ExpiryDate { get; set; }
}
