using System;
using System.Collections.Generic;

namespace be.Infrastructure.Persistence.Generated.Models;

public partial class StockMovement
{
    public Guid Id { get; set; }

    public Guid LotProductId { get; set; }

    public Guid? IssueLineId { get; set; }

    public decimal QuantityDelta { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public virtual IssueLine? IssueLine { get; set; }

    public virtual LotProduct LotProduct { get; set; } = null!;
}
