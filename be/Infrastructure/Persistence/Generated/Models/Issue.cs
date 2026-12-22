using System;
using System.Collections.Generic;

namespace be.Infrastructure.Persistence.Generated.Models;

public partial class Issue
{
    public Guid Id { get; set; }

    public string IssueNo { get; set; } = null!;

    public string Status { get; set; } = null!;

    public string? Recipient { get; set; }

    public DateOnly IssueDate { get; set; }

    public string? Note { get; set; }

    public Guid CreatedByUserId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? ConfirmedAt { get; set; }

    public virtual User CreatedByUser { get; set; } = null!;

    public virtual ICollection<IssueLine> IssueLines { get; set; } = new List<IssueLine>();
}
