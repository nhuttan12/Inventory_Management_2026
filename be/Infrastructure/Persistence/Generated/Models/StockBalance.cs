using System;
using System.Collections.Generic;

namespace be.Infrastructure.Persistence.Generated.Models;

public partial class StockBalance
{
    public Guid LotProductId { get; set; }

    public decimal Quantity { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public DateTimeOffset UpdatedAt { get; set; }

    public virtual LotProduct LotProduct { get; set; } = null!;
}
