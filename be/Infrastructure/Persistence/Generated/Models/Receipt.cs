using System;
using System.Collections.Generic;

namespace be.Infrastructure.Persistence.Generated.Models;

public partial class Receipt
{
    public Guid Id { get; set; }

    public string ReceiptNo { get; set; } = null!;

    public string Status { get; set; } = null!;

    public string? SupplierName { get; set; }

    public DateOnly ReceiptDate { get; set; }

    public string? Note { get; set; }

    public Guid CreatedByUserId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public virtual User CreatedByUser { get; set; } = null!;

    public virtual ICollection<ReceiptBatch> ReceiptBatches { get; set; } = new List<ReceiptBatch>();
}
