using System;
using System.Collections.Generic;

namespace be.Infrastructure.Persistence.Generated.Models;

public partial class MenuOption
{
    public Guid Id { get; set; }

    public Guid OptionGroupId { get; set; }

    public string Name { get; set; } = null!;

    public decimal PriceAdjustment { get; set; }

    public bool IsActive { get; set; }

    public virtual ICollection<MenuOptionRecipe> MenuOptionRecipes { get; set; } = new List<MenuOptionRecipe>();

    public virtual OptionGroup OptionGroup { get; set; } = null!;
}
