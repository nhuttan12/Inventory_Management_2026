using System;
using System.Collections.Generic;

namespace be.Infrastructure.Persistence.Generated.Models;

public partial class MenuItemRecipe
{
    public Guid MenuItemSizeId { get; set; }

    public Guid ProductId { get; set; }

    public decimal Quantity { get; set; }

    public virtual MenuItemSize MenuItemSize { get; set; } = null!;

    public virtual Product Product { get; set; } = null!;
}
