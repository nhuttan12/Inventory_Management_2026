using System;
using System.Collections.Generic;

namespace be.Infrastructure.Persistence.Generated.Models;

public partial class LotProduct
{
    public Guid Id { get; set; }

    public Guid ReceiptLotId { get; set; }

    public Guid ProductId { get; set; }

    public decimal ReceivedQuantity { get; set; }

    public string Unit { get; set; } = null!;

    public DateOnly? ManufacturedDate { get; set; }

    public DateOnly? ExpiryDate { get; set; }

    public virtual ICollection<IssueLine> IssueLines { get; set; } = new List<IssueLine>();

    public virtual Product Product { get; set; } = null!;

    public virtual ReceiptLot ReceiptLot { get; set; } = null!;

    public virtual StockBalance? StockBalance { get; set; }

    public virtual StockMovement? StockMovement { get; set; }
}
