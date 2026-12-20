using System;
using System.Collections.Generic;

namespace ECommerceSaaS.Infrastructure.Generated;

public partial class Customer
{
    public int CustomerId { get; set; }

    public int AccountId { get; set; }

    public int BranchId { get; set; }

    public int UserId { get; set; }

    public string Code { get; set; } = null!;

    public string Name { get; set; } = null!;

    public string? NameBn { get; set; }

    public string? Email { get; set; }

    public string? Phone { get; set; }

    public byte CustomerType { get; set; }

    public decimal CreditLimit { get; set; }

    public decimal Balance { get; set; }

    public bool EmailInvoices { get; set; }

    public bool IsActive { get; set; }

    public bool IsDeleted { get; set; }

    public DateTime CreatedAt { get; set; }

    public int CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public int? UpdatedBy { get; set; }
}
