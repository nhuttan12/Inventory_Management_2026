using System;
using System.Collections.Generic;

namespace be.Infrastructure.Persistence.Generated.Models;

public partial class VwAuthUser
{
    public Guid Id { get; set; }

    public string UserName { get; set; } = null!;

    public string DisplayName { get; set; } = null!;

    public string? PasswordHash { get; set; }

    public bool IsActive { get; set; }
}
