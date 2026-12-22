using System;
using System.Collections.Generic;

namespace be.Infrastructure.Persistence.Generated.Models;

public partial class VwMenuItemOption
{
    public Guid MenuItemId { get; set; }

    public Guid OptionGroupId { get; set; }

    public string GroupName { get; set; } = null!;

    public int MinSelections { get; set; }

    public int MaxSelections { get; set; }

    public Guid? MenuOptionId { get; set; }

    public string? OptionName { get; set; }

    public decimal? PriceAdjustment { get; set; }

    public bool? IsActive { get; set; }
}
