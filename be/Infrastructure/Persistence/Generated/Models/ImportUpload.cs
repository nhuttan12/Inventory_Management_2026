using System;
using System.Collections.Generic;

namespace be.Infrastructure.Persistence.Generated.Models;

public partial class ImportUpload
{
    public Guid Id { get; set; }

    public Guid ChatSessionId { get; set; }

    public Guid UploadedByUserId { get; set; }

    public string OriginalName { get; set; } = null!;

    public string StorageKey { get; set; } = null!;

    public string FileHash { get; set; } = null!;

    public string Status { get; set; } = null!;

    public Guid? ReceiptBatchId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public virtual ChatSession ChatSession { get; set; } = null!;

    public virtual ICollection<ImportValidationError> ImportValidationErrors { get; set; } = new List<ImportValidationError>();

    public virtual ReceiptBatch? ReceiptBatch { get; set; }

    public virtual User UploadedByUser { get; set; } = null!;
}
