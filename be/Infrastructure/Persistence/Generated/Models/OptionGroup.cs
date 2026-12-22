using System;
using System.Collections.Generic;

namespace be.Infrastructure.Persistence.Generated.Models;

public partial class OptionGroup
{
    public Guid Id { get; set; }

    public string Name { get; set; } = null!;

    public int MinSelections { get; set; }

    public int MaxSelections { get; set; }

    public bool IsActive { get; set; }

    public virtual ICollection<MenuOption> MenuOptions { get; set; } = new List<MenuOption>();

    public virtual ICollection<MenuItem> MenuItems { get; set; } = new List<MenuItem>();
}
