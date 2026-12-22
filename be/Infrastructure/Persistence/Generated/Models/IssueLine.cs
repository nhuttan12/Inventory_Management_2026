using System;
using System.Collections.Generic;

namespace be.Infrastructure.Persistence.Generated.Models;

public partial class IssueLine
{
    public Guid Id { get; set; }

    public Guid IssueId { get; set; }

    public Guid LotProductId { get; set; }

    public decimal Quantity { get; set; }

    public virtual Issue Issue { get; set; } = null!;

    public virtual LotProduct LotProduct { get; set; } = null!;

    public virtual ICollection<StockMovement> StockMovements { get; set; } = new List<StockMovement>();
}
