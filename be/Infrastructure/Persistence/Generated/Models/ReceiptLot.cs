using System;
using System.Collections.Generic;

namespace be.Infrastructure.Persistence.Generated.Models;

public partial class ReceiptLot
{
    public Guid Id { get; set; }

    public Guid ReceiptBatchId { get; set; }

    public string LotCode { get; set; } = null!;

    public string? Note { get; set; }

    public virtual ICollection<LotProduct> LotProducts { get; set; } = new List<LotProduct>();

    public virtual ReceiptBatch ReceiptBatch { get; set; } = null!;
}
