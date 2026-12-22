using System;
using System.Collections.Generic;

namespace be.Infrastructure.Persistence.Generated.Models;

public partial class MenuItem
{
    public Guid Id { get; set; }

    public Guid MenuCategoryId { get; set; }

    public string Code { get; set; } = null!;

    public string Name { get; set; } = null!;

    public string? Description { get; set; }

    public bool IsActive { get; set; }

    public virtual MenuCategory MenuCategory { get; set; } = null!;

    public virtual ICollection<MenuItemSize> MenuItemSizes { get; set; } = new List<MenuItemSize>();

    public virtual ICollection<OptionGroup> OptionGroups { get; set; } = new List<OptionGroup>();
}
