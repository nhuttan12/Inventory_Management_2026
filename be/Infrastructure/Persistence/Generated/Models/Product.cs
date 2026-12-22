using System;
using System.Collections.Generic;

namespace be.Infrastructure.Persistence.Generated.Models;

public partial class Product
{
    public Guid Id { get; set; }

    public string Sku { get; set; } = null!;

    public string Name { get; set; } = null!;

    public string Unit { get; set; } = null!;

    public decimal MinStock { get; set; }

    public bool IsActive { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public virtual ICollection<LotProduct> LotProducts { get; set; } = new List<LotProduct>();

    public virtual ICollection<MenuItemRecipe> MenuItemRecipes { get; set; } = new List<MenuItemRecipe>();

    public virtual ICollection<MenuOptionRecipe> MenuOptionRecipes { get; set; } = new List<MenuOptionRecipe>();
}
