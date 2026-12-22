using System;
using System.Collections.Generic;

namespace be.Infrastructure.Persistence.Generated.Models;

public partial class VwInventoryIssue
{
    public Guid IssueId { get; set; }

    public string IssueNo { get; set; } = null!;

    public string Status { get; set; } = null!;

    public string? Recipient { get; set; }

    public DateOnly IssueDate { get; set; }

    public Guid? IssueLineId { get; set; }

    public Guid? LotProductId { get; set; }

    public string? Sku { get; set; }

    public string? ProductName { get; set; }

    public string? LotCode { get; set; }

    public decimal? Quantity { get; set; }

    public string? Unit { get; set; }
}
