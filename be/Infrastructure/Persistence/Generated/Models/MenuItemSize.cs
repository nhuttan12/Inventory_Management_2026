using System;
using System.Collections.Generic;

namespace be.Infrastructure.Persistence.Generated.Models;

public partial class MenuItemSize
{
    public Guid Id { get; set; }

    public Guid MenuItemId { get; set; }

    public Guid MenuSizeId { get; set; }

    public decimal Price { get; set; }

    public bool IsActive { get; set; }

    public virtual MenuItem MenuItem { get; set; } = null!;

    public virtual ICollection<MenuItemRecipe> MenuItemRecipes { get; set; } = new List<MenuItemRecipe>();

    public virtual MenuSize MenuSize { get; set; } = null!;
}
