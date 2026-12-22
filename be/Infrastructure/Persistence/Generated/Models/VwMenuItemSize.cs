using System;
using System.Collections.Generic;

namespace be.Infrastructure.Persistence.Generated.Models;

public partial class VwMenuItemSize
{
    public Guid MenuItemSizeId { get; set; }

    public Guid MenuItemId { get; set; }

    public Guid MenuSizeId { get; set; }

    public string Code { get; set; } = null!;

    public string Name { get; set; } = null!;

    public decimal Price { get; set; }

    public bool IsActive { get; set; }
}
