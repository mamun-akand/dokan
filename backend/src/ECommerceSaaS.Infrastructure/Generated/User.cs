using System;
using System.Collections.Generic;

namespace ECommerceSaaS.Infrastructure.Generated;

public partial class User
{
    public int UserId { get; set; }

    public int AccountId { get; set; }

    public int BranchId { get; set; }

    public string UserName { get; set; } = null!;

    public string? Email { get; set; }

    public string? Phone { get; set; }

    public string FullName { get; set; } = null!;

    public string PasswordHash { get; set; } = null!;

    public Guid SecurityStamp { get; set; }

    public byte UserType { get; set; }

    public bool IsEmailConfirmed { get; set; }

    public bool IsPhoneConfirmed { get; set; }

    public DateTime? LastLoginAt { get; set; }

    public int AccessFailedCount { get; set; }

    public DateTime? LockoutEndAt { get; set; }

    public bool IsActive { get; set; }

    public bool IsDeleted { get; set; }

    public DateTime CreatedAt { get; set; }

    public int CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public int? UpdatedBy { get; set; }
}
