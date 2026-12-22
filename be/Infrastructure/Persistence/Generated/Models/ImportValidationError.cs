using System;
using System.Collections.Generic;

namespace be.Infrastructure.Persistence.Generated.Models;

public partial class ImportValidationError
{
    public Guid Id { get; set; }

    public Guid ImportUploadId { get; set; }

    public string? SheetName { get; set; }

    public int? RowNumber { get; set; }

    public string? ColumnName { get; set; }

    public string Message { get; set; } = null!;

    public virtual ImportUpload ImportUpload { get; set; } = null!;
}
