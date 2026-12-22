using System;
using System.Collections.Generic;

namespace be.Infrastructure.Persistence.Generated.Models;

public partial class ReceiptBatch
{
    public Guid Id { get; set; }

    public Guid ReceiptId { get; set; }

    public int BatchNo { get; set; }

    public DateOnly ReceivedDate { get; set; }

    public string Status { get; set; } = null!;

    public DateTimeOffset? ConfirmedAt { get; set; }

    public Guid CreatedByUserId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public virtual User CreatedByUser { get; set; } = null!;

    public virtual ICollection<ImportUpload> ImportUploads { get; set; } = new List<ImportUpload>();

    public virtual Receipt Receipt { get; set; } = null!;

    public virtual ICollection<ReceiptLot> ReceiptLots { get; set; } = new List<ReceiptLot>();
}
