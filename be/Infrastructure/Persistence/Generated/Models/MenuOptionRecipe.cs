using System;
using System.Collections.Generic;

namespace be.Infrastructure.Persistence.Generated.Models;

public partial class MenuOptionRecipe
{
    public Guid MenuOptionId { get; set; }

    public Guid ProductId { get; set; }

    public decimal Quantity { get; set; }

    public virtual MenuOption MenuOption { get; set; } = null!;

    public virtual Product Product { get; set; } = null!;
}
