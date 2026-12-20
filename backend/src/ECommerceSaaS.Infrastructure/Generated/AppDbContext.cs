using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace ECommerceSaaS.Infrastructure.Generated;

public partial class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Account> Accounts { get; set; }

    public virtual DbSet<AccountCategory> AccountCategories { get; set; }

    public virtual DbSet<Branch> Branches { get; set; }

    public virtual DbSet<Brand> Brands { get; set; }

    public virtual DbSet<Cart> Carts { get; set; }

    public virtual DbSet<CartItem> CartItems { get; set; }

    public virtual DbSet<Category> Categories { get; set; }

    public virtual DbSet<Coupon> Coupons { get; set; }

    public virtual DbSet<CouponUsage> CouponUsages { get; set; }

    public virtual DbSet<Customer> Customers { get; set; }

    public virtual DbSet<CustomerAddress> CustomerAddresses { get; set; }

    public virtual DbSet<Delivery> Deliveries { get; set; }

    public virtual DbSet<DeviceToken> DeviceTokens { get; set; }

    public virtual DbSet<DeliveryStatusHistory> DeliveryStatusHistories { get; set; }

    public virtual DbSet<InventoryHeader> InventoryHeaders { get; set; }

    public virtual DbSet<InventoryRow> InventoryRows { get; set; }

    public virtual DbSet<Item> Items { get; set; }

    public virtual DbSet<ItemBranchPrice> ItemBranchPrices { get; set; }

    public virtual DbSet<ItemBranchWarehouseStock> ItemBranchWarehouseStocks { get; set; }

    public virtual DbSet<ItemImage> ItemImages { get; set; }

    public virtual DbSet<ItemPriceHistory> ItemPriceHistories { get; set; }

    public virtual DbSet<ItemReference> ItemReferences { get; set; }

    public virtual DbSet<ItemVariant> ItemVariants { get; set; }

    public virtual DbSet<NumberSeries> NumberSeries { get; set; }

    public virtual DbSet<OrderHeader> OrderHeaders { get; set; }

    public virtual DbSet<OrderRequest> OrderRequests { get; set; }

    public virtual DbSet<OrderRow> OrderRows { get; set; }

    public virtual DbSet<OrderStatusHistory> OrderStatusHistories { get; set; }

    public virtual DbSet<Payment> Payments { get; set; }

    public virtual DbSet<PaymentTransaction> PaymentTransactions { get; set; }

    public virtual DbSet<Permission> Permissions { get; set; }

    public virtual DbSet<ProductSourceCache> ProductSourceCaches { get; set; }

    public virtual DbSet<Promotion> Promotions { get; set; }

    public virtual DbSet<PromotionItem> PromotionItems { get; set; }

    public virtual DbSet<PurchaseHeader> PurchaseHeaders { get; set; }

    public virtual DbSet<PurchaseRow> PurchaseRows { get; set; }

    public virtual DbSet<RefreshToken> RefreshTokens { get; set; }

    public virtual DbSet<Role> Roles { get; set; }

    public virtual DbSet<RolePermission> RolePermissions { get; set; }

    public virtual DbSet<Supplier> Suppliers { get; set; }

    public virtual DbSet<Unit> Units { get; set; }

    public virtual DbSet<User> Users { get; set; }

    public virtual DbSet<UserBranch> UserBranches { get; set; }

    public virtual DbSet<UserRole> UserRoles { get; set; }

    public virtual DbSet<VerificationCode> VerificationCodes { get; set; }

    public virtual DbSet<Warehouse> Warehouses { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Account>(entity =>
        {
            entity.ToTable("Account");

            entity.HasIndex(e => e.AccountCode, "UQ_Account_AccountCode")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.AccountCode).HasMaxLength(50);
            entity.Property(e => e.AddressLine1).HasMaxLength(250);
            entity.Property(e => e.AddressLine2).HasMaxLength(250);
            entity.Property(e => e.City).HasMaxLength(100);
            entity.Property(e => e.CountryCode)
                .HasMaxLength(2)
                .IsUnicode(false)
                .IsFixedLength();
            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.CurrencyCode)
                .HasMaxLength(3)
                .IsUnicode(false)
                .HasDefaultValue("BDT")
                .IsFixedLength();
            entity.Property(e => e.Email).HasMaxLength(150);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.LegalName).HasMaxLength(200);
            entity.Property(e => e.LogoUrl).HasMaxLength(500);
            entity.Property(e => e.Name).HasMaxLength(200);
            entity.Property(e => e.NameBn).HasMaxLength(200);
            entity.Property(e => e.Phone).HasMaxLength(30);
            entity.Property(e => e.PostalCode).HasMaxLength(20);
            entity.Property(e => e.State).HasMaxLength(100);
            entity.Property(e => e.TimeZoneId)
                .HasMaxLength(100)
                .HasDefaultValue("Asia/Dhaka");
            entity.Property(e => e.UpdatedAt).HasPrecision(3);
        });

        modelBuilder.Entity<AccountCategory>(entity =>
        {
            entity.HasKey(e => new { e.AccountId, e.CategoryId });

            entity.ToTable("AccountCategory");

            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.UpdatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
        });

        modelBuilder.Entity<Branch>(entity =>
        {
            entity.ToTable("Branch");

            entity.HasIndex(e => e.AccountId, "IX_Branch_Account").HasFilter("([IsDeleted]=(0))");

            entity.HasIndex(e => new { e.AccountId, e.BranchCode }, "UQ_Branch_Account_Code")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.AddressLine1).HasMaxLength(250);
            entity.Property(e => e.AddressLine2).HasMaxLength(250);
            entity.Property(e => e.BranchCode).HasMaxLength(50);
            entity.Property(e => e.City).HasMaxLength(100);
            entity.Property(e => e.CountryCode)
                .HasMaxLength(2)
                .IsUnicode(false)
                .IsFixedLength();
            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.DeliveryCharge).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.Email).HasMaxLength(150);
            entity.Property(e => e.FreeDeliveryAbove).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.Latitude).HasColumnType("decimal(9, 6)");
            entity.Property(e => e.Longitude).HasColumnType("decimal(9, 6)");
            entity.Property(e => e.Name).HasMaxLength(200);
            entity.Property(e => e.NameBn).HasMaxLength(200);
            entity.Property(e => e.Phone).HasMaxLength(30);
            entity.Property(e => e.PostalCode).HasMaxLength(20);
            entity.Property(e => e.State).HasMaxLength(100);
            entity.Property(e => e.UpdatedAt).HasPrecision(3);
        });

        modelBuilder.Entity<Brand>(entity =>
        {
            entity.ToTable("Brand");

            entity.HasIndex(e => new { e.AccountId, e.Name }, "IX_Brand_Account_Name").HasFilter("([IsDeleted]=(0))");

            entity.HasIndex(e => new { e.AccountId, e.Slug }, "UQ_Brand_Account_Slug")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.LogoUrl).HasMaxLength(500);
            entity.Property(e => e.Name).HasMaxLength(200);
            entity.Property(e => e.NameBn).HasMaxLength(200);
            entity.Property(e => e.Slug).HasMaxLength(200);
            entity.Property(e => e.UpdatedAt).HasPrecision(3);
        });

        modelBuilder.Entity<Cart>(entity =>
        {
            entity.ToTable("Cart");

            entity.HasIndex(e => new { e.AccountId, e.CustomerId, e.Status }, "IX_Cart_Customer");

            entity.Property(e => e.CouponCode).HasMaxLength(50);
            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.ExpiresAt).HasPrecision(3);
            entity.Property(e => e.Status).HasDefaultValue((byte)1);
            entity.Property(e => e.UpdatedAt).HasPrecision(3);
        });

        modelBuilder.Entity<CartItem>(entity =>
        {
            entity.ToTable("CartItem");

            entity.HasIndex(e => new { e.AccountId, e.CartId }, "IX_CartItem_Cart");

            entity.Property(e => e.AddedRate).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.Quantity).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.UpdatedAt).HasPrecision(3);
        });

        modelBuilder.Entity<Category>(entity =>
        {
            entity.ToTable("Category");

            entity.HasIndex(e => new { e.AccountId, e.ParentCategoryId }, "IX_Category_Account_Parent").HasFilter("([IsDeleted]=(0))");

            entity.HasIndex(e => new { e.AccountId, e.Slug }, "UQ_Category_Account_Slug")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.DescriptionBn).HasMaxLength(500);
            entity.Property(e => e.ImageUrl).HasMaxLength(500);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.Name).HasMaxLength(200);
            entity.Property(e => e.NameBn).HasMaxLength(200);
            entity.Property(e => e.Slug).HasMaxLength(200);
            entity.Property(e => e.UpdatedAt).HasPrecision(3);
        });

        modelBuilder.Entity<Coupon>(entity =>
        {
            entity.ToTable("Coupon");

            entity.HasIndex(e => new { e.AccountId, e.Code }, "UQ_Coupon_Account_Code")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.Code).HasMaxLength(50);
            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.DiscountValue).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.EndsAt).HasPrecision(3);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.MaxDiscountAmount).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.MinOrderAmount).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.Name).HasMaxLength(200);
            entity.Property(e => e.NameBn).HasMaxLength(200);
            entity.Property(e => e.StartsAt).HasPrecision(3);
            entity.Property(e => e.UpdatedAt).HasPrecision(3);
        });

        modelBuilder.Entity<CouponUsage>(entity =>
        {
            entity.HasKey(e => e.UsageId);

            entity.ToTable("CouponUsage");

            entity.HasIndex(e => new { e.AccountId, e.CouponId, e.CustomerId }, "IX_CouponUsage_Coupon_Customer");

            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.DiscountAmount).HasColumnType("decimal(18, 4)");
        });

        modelBuilder.Entity<Customer>(entity =>
        {
            entity.ToTable("Customer");

            entity.HasIndex(e => new { e.AccountId, e.Phone }, "IX_Customer_Account_Phone").HasFilter("([IsDeleted]=(0))");

            entity.HasIndex(e => new { e.AccountId, e.UserId }, "IX_Customer_Account_User").HasFilter("([IsDeleted]=(0))");

            entity.HasIndex(e => new { e.AccountId, e.Code }, "UQ_Customer_Account_Code")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.Balance).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.Code).HasMaxLength(50);
            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.CreditLimit).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.CustomerType).HasDefaultValue((byte)1);
            entity.Property(e => e.Email).HasMaxLength(256);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.Name).HasMaxLength(200);
            entity.Property(e => e.NameBn).HasMaxLength(200);
            entity.Property(e => e.Phone).HasMaxLength(30);
            entity.Property(e => e.UpdatedAt).HasPrecision(3);
        });

        modelBuilder.Entity<CustomerAddress>(entity =>
        {
            entity.HasKey(e => e.AddressId);

            entity.ToTable("CustomerAddress");

            entity.HasIndex(e => new { e.AccountId, e.CustomerId }, "IX_CustomerAddress_Customer").HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.AddressLine1).HasMaxLength(250);
            entity.Property(e => e.AddressLine2).HasMaxLength(250);
            entity.Property(e => e.Area).HasMaxLength(100);
            entity.Property(e => e.City).HasMaxLength(100);
            entity.Property(e => e.CountryCode)
                .HasMaxLength(2)
                .IsUnicode(false)
                .HasDefaultValue("BD")
                .IsFixedLength();
            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.Label).HasMaxLength(50);
            entity.Property(e => e.Latitude).HasColumnType("decimal(9, 6)");
            entity.Property(e => e.Longitude).HasColumnType("decimal(9, 6)");
            entity.Property(e => e.Phone).HasMaxLength(30);
            entity.Property(e => e.PostalCode).HasMaxLength(20);
            entity.Property(e => e.RecipientName).HasMaxLength(150);
            entity.Property(e => e.UpdatedAt).HasPrecision(3);
        });

        modelBuilder.Entity<DeviceToken>(entity =>
        {
            entity.ToTable("DeviceToken");

            entity.HasIndex(e => new { e.AccountId, e.UserId }, "IX_DeviceToken_Account_User");

            entity.HasIndex(e => e.Token, "UQ_DeviceToken_Token").IsUnique();

            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.Language)
                .HasMaxLength(5)
                .HasDefaultValue("en");
            entity.Property(e => e.Sound)
                .HasMaxLength(30)
                .HasDefaultValue("chime");
            entity.Property(e => e.LastSeenAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.Platform)
                .HasMaxLength(20)
                .HasDefaultValue("android");
            entity.Property(e => e.Token).HasMaxLength(400);
        });

        modelBuilder.Entity<Delivery>(entity =>
        {
            entity.ToTable("Delivery");

            entity.HasIndex(e => new { e.AccountId, e.BranchId, e.Status }, "IX_Delivery_Branch_Status");

            entity.HasIndex(e => new { e.AccountId, e.OrderHeaderId }, "IX_Delivery_Order");

            entity.Property(e => e.CourierName).HasMaxLength(100);
            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.DeliveredAt).HasPrecision(3);
            entity.Property(e => e.ExpectedAt).HasPrecision(3);
            entity.Property(e => e.Remarks).HasMaxLength(250);
            entity.Property(e => e.RiderName).HasMaxLength(100);
            entity.Property(e => e.RiderPhone).HasMaxLength(30);
            entity.Property(e => e.Status).HasDefaultValue((byte)1);
            entity.Property(e => e.TrackingNo).HasMaxLength(100);
            entity.Property(e => e.UpdatedAt).HasPrecision(3);
        });

        modelBuilder.Entity<DeliveryStatusHistory>(entity =>
        {
            entity.HasKey(e => e.HistoryId);

            entity.ToTable("DeliveryStatusHistory");

            entity.HasIndex(e => new { e.AccountId, e.DeliveryId, e.CreatedAt }, "IX_DeliveryStatusHistory_Delivery");

            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.Remarks).HasMaxLength(250);
        });

        modelBuilder.Entity<InventoryHeader>(entity =>
        {
            entity.HasKey(e => e.HeaderId);

            entity.ToTable("InventoryHeader");

            entity.HasIndex(e => new { e.AccountId, e.BranchId, e.TransactionDate }, "IX_InventoryHeader_Date").HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.PostedAt).HasPrecision(3);
            entity.Property(e => e.Reason).HasMaxLength(250);
            entity.Property(e => e.ReferenceNo).HasMaxLength(50);
            entity.Property(e => e.Remarks).HasMaxLength(500);
            entity.Property(e => e.SourceDocumentType).HasMaxLength(30);
            entity.Property(e => e.Status).HasDefaultValue((byte)1);
            entity.Property(e => e.TotalAmount).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.TotalQuantity).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.TransactionDate)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.UpdatedAt).HasPrecision(3);
        });

        modelBuilder.Entity<InventoryRow>(entity =>
        {
            entity.HasKey(e => e.RowId);

            entity.ToTable("InventoryRow");

            entity.HasIndex(e => new { e.AccountId, e.HeaderId }, "IX_InventoryRow_Header");

            entity.HasIndex(e => new { e.AccountId, e.BranchId, e.WarehouseId, e.ItemId, e.CreatedAt }, "IX_InventoryRow_Item");

            entity.Property(e => e.Amount).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.BalanceAfter).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.Quantity).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.Rate).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.Remarks).HasMaxLength(250);
        });

        modelBuilder.Entity<Item>(entity =>
        {
            entity.ToTable("Item");

            entity.HasIndex(e => new { e.AccountId, e.Barcode }, "IX_Item_Account_Barcode").HasFilter("([IsDeleted]=(0) AND [Barcode] IS NOT NULL)");

            entity.HasIndex(e => new { e.AccountId, e.CategoryId, e.Name }, "IX_Item_Account_Category").HasFilter("([IsDeleted]=(0))");

            entity.HasIndex(e => new { e.AccountId, e.Code }, "UQ_Item_Account_Code")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.HasIndex(e => new { e.AccountId, e.Sku }, "UQ_Item_Account_Sku")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0) AND [Sku] IS NOT NULL)");

            entity.Property(e => e.Barcode).HasMaxLength(100);
            entity.Property(e => e.Code).HasMaxLength(50);
            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.IsSellableOnline).HasDefaultValue(true);
            entity.Property(e => e.Mrp).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.Name).HasMaxLength(250);
            entity.Property(e => e.NameBn).HasMaxLength(250);
            entity.Property(e => e.PrimaryImageUrl).HasMaxLength(500);
            entity.Property(e => e.PurchasePrice).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.ReorderLevel).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.SellingPrice).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.ShortDescription).HasMaxLength(500);
            entity.Property(e => e.ShortDescriptionBn).HasMaxLength(500);
            entity.Property(e => e.Sku).HasMaxLength(100);
            entity.Property(e => e.TaxPercentage).HasColumnType("decimal(9, 4)");
            entity.Property(e => e.UpdatedAt).HasPrecision(3);
        });

        modelBuilder.Entity<ItemBranchPrice>(entity =>
        {
            entity.ToTable("ItemBranchPrice");

            entity.HasIndex(e => new { e.AccountId, e.BranchId, e.ItemId, e.VariantId }, "IX_ItemBranchPrice_Lookup").HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.EffectiveFrom).HasPrecision(3);
            entity.Property(e => e.EffectiveTo).HasPrecision(3);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.PurchasePrice).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.SellingPrice).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.UpdatedAt).HasPrecision(3);
        });

        modelBuilder.Entity<ItemBranchWarehouseStock>(entity =>
        {
            entity.ToTable("ItemBranchWarehouseStock");

            entity.HasIndex(e => new { e.AccountId, e.ItemId }, "IX_ItemBranchWarehouseStock_Item");

            entity.HasIndex(e => new { e.AccountId, e.BranchId, e.WarehouseId, e.ItemId, e.VariantId }, "UQ_ItemBranchWarehouseStock_Business").IsUnique();

            entity.Property(e => e.AvailableQuantity)
                .HasComputedColumnSql("([Quantity]-[ReservedQuantity])", true)
                .HasColumnType("decimal(19, 4)");
            entity.Property(e => e.AverageCost).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.LastMovementAt).HasPrecision(3);
            entity.Property(e => e.Quantity).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.ReservedQuantity).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();
            entity.Property(e => e.UpdatedAt).HasPrecision(3);
        });

        modelBuilder.Entity<ItemImage>(entity =>
        {
            entity.ToTable("ItemImage");

            entity.HasIndex(e => new { e.AccountId, e.ItemId, e.VariantId, e.SortOrder }, "IX_ItemImage_Account_Item").HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.AltText).HasMaxLength(200);
            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.ImageUrl).HasMaxLength(500);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.UpdatedAt).HasPrecision(3);
        });

        modelBuilder.Entity<ItemPriceHistory>(entity =>
        {
            entity.HasKey(e => e.PriceHistoryId);

            entity.ToTable("ItemPriceHistory");

            entity.HasIndex(e => new { e.AccountId, e.ItemId, e.VariantId, e.ChangedAt }, "IX_ItemPriceHistory_Item").IsDescending(false, false, false, true);

            entity.Property(e => e.ChangedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.NewMrp).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.NewPurchasePrice).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.NewSellingPrice).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.OldMrp).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.OldPurchasePrice).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.OldSellingPrice).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.Source)
                .HasMaxLength(30)
                .HasDefaultValue("manual");
        });

        modelBuilder.Entity<ItemReference>(entity =>
        {
            entity.ToTable("ItemReference");

            entity.HasIndex(e => e.BarcodeKey, "IX_ItemReference_BarcodeKey").HasFilter("([BarcodeKey] IS NOT NULL)");

            entity.HasIndex(e => new { e.Source, e.SourceItemId }, "UX_ItemReference_Source_Item").IsUnique();

            entity.Property(e => e.AiCheckedAt).HasPrecision(3);
            entity.Property(e => e.AiNameBn).HasMaxLength(300);
            entity.Property(e => e.AiNameEn).HasMaxLength(300);
            entity.Property(e => e.Barcode).HasMaxLength(100);
            entity.Property(e => e.BarcodeKey)
                .HasMaxLength(14)
                .IsUnicode(false);
            entity.Property(e => e.CategoryName).HasMaxLength(150);
            entity.Property(e => e.ImportedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.ItemCode).HasMaxLength(100);
            entity.Property(e => e.ItemName).HasMaxLength(300);
            entity.Property(e => e.MinorCategoryName).HasMaxLength(150);
            entity.Property(e => e.Mrp).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.PrintedItemCode).HasMaxLength(100);
            entity.Property(e => e.Source)
                .HasMaxLength(20)
                .HasDefaultValue("shwapno");
            entity.Property(e => e.SourceUpdatedAt).HasPrecision(3);
            entity.Property(e => e.SubCategoryName).HasMaxLength(150);
            entity.Property(e => e.UomName).HasMaxLength(50);
        });

        modelBuilder.Entity<ItemVariant>(entity =>
        {
            entity.HasKey(e => e.VariantId);

            entity.ToTable("ItemVariant");

            entity.HasIndex(e => new { e.AccountId, e.ItemId }, "IX_ItemVariant_Account_Item").HasFilter("([IsDeleted]=(0))");

            entity.HasIndex(e => new { e.AccountId, e.Sku }, "UQ_ItemVariant_Account_Sku")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0) AND [Sku] IS NOT NULL)");

            entity.Property(e => e.Attribute1Name).HasMaxLength(50);
            entity.Property(e => e.Attribute1Value).HasMaxLength(100);
            entity.Property(e => e.Attribute2Name).HasMaxLength(50);
            entity.Property(e => e.Attribute2Value).HasMaxLength(100);
            entity.Property(e => e.Attribute3Name).HasMaxLength(50);
            entity.Property(e => e.Attribute3Value).HasMaxLength(100);
            entity.Property(e => e.Barcode).HasMaxLength(100);
            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.PurchasePrice).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.SellingPrice).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.Sku).HasMaxLength(100);
            entity.Property(e => e.UpdatedAt).HasPrecision(3);
            entity.Property(e => e.VariantName).HasMaxLength(250);
            entity.Property(e => e.VariantNameBn).HasMaxLength(250);
        });

        modelBuilder.Entity<NumberSeries>(entity =>
        {
            entity.HasIndex(e => new { e.AccountId, e.BranchId, e.SeriesCode }, "UQ_NumberSeries_Account_Branch_Code")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.LastResetAt).HasPrecision(3);
            entity.Property(e => e.NextNumber).HasDefaultValue(1L);
            entity.Property(e => e.PaddingLength).HasDefaultValue((byte)6);
            entity.Property(e => e.Prefix).HasMaxLength(20);
            entity.Property(e => e.SeriesCode).HasMaxLength(30);
            entity.Property(e => e.Suffix).HasMaxLength(20);
            entity.Property(e => e.UpdatedAt).HasPrecision(3);
        });

        modelBuilder.Entity<OrderRequest>(entity =>
        {
            entity.HasKey(e => e.RequestId);
            entity.ToTable("OrderRequest");
            entity.HasIndex(e => e.HeaderId, "IX_OrderRequest_Header");
            entity.Property(e => e.Name).HasMaxLength(200);
            entity.Property(e => e.Quantity).HasColumnType("decimal(18, 3)");
            entity.Property(e => e.AddedQuantity).HasColumnType("decimal(18, 3)");
            entity.Property(e => e.Rate).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.Status).HasDefaultValue((byte)1);
            entity.Property(e => e.CreatedAt).HasPrecision(3).HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.ResolvedAt).HasPrecision(3);
        });

        modelBuilder.Entity<OrderHeader>(entity =>
        {
            entity.Property(e => e.Channel).HasDefaultValue((byte)1);
            entity.HasKey(e => e.HeaderId);

            entity.ToTable("OrderHeader");

            entity.HasIndex(e => new { e.AccountId, e.BranchId, e.Status, e.OrderDate }, "IX_OrderHeader_Branch_Status").HasFilter("([IsDeleted]=(0))");

            entity.HasIndex(e => new { e.AccountId, e.CustomerId, e.OrderDate }, "IX_OrderHeader_Customer");

            entity.HasIndex(e => new { e.AccountId, e.OrderNo }, "UQ_OrderHeader_No").IsUnique();

            entity.Property(e => e.CancelReason).HasMaxLength(250);
            entity.Property(e => e.CancelledAt).HasPrecision(3);
            entity.Property(e => e.CouponCode).HasMaxLength(50);
            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.DeliveredAt).HasPrecision(3);
            entity.Property(e => e.DeliveryCharge).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.DiscountAmount).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.Notes).HasMaxLength(500);
            entity.Property(e => e.OrderDate)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.OrderNo).HasMaxLength(50);
            entity.Property(e => e.PaymentMethod).HasDefaultValue((byte)1);
            entity.Property(e => e.PaymentStatus).HasDefaultValue((byte)1);
            entity.Property(e => e.ShippingAddressLine1).HasMaxLength(250);
            entity.Property(e => e.ShippingAddressLine2).HasMaxLength(250);
            entity.Property(e => e.ShippingArea).HasMaxLength(100);
            entity.Property(e => e.ShippingCity).HasMaxLength(100);
            entity.Property(e => e.ShippingName).HasMaxLength(150);
            entity.Property(e => e.ShippingPhone).HasMaxLength(30);
            entity.Property(e => e.ShippingPostalCode).HasMaxLength(20);
            entity.Property(e => e.Status).HasDefaultValue((byte)2);
            entity.Property(e => e.SubTotal).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.TaxAmount).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.TotalAmount).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.UpdatedAt).HasPrecision(3);
        });

        modelBuilder.Entity<OrderRow>(entity =>
        {
            entity.HasKey(e => e.RowId);

            entity.ToTable("OrderRow");

            entity.HasIndex(e => new { e.AccountId, e.HeaderId }, "IX_OrderRow_Header");

            entity.HasIndex(e => new { e.AccountId, e.BranchId, e.ItemId, e.CreatedAt }, "IX_OrderRow_Item");

            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.DiscountAmount).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.ImageUrl).HasMaxLength(500);
            entity.Property(e => e.ItemName).HasMaxLength(250);
            entity.Property(e => e.ItemNameBn).HasMaxLength(250);
            entity.Property(e => e.LineAmount).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.LineTotal).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.Mrp).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.Quantity).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.Rate).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.TaxAmount).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.TaxPercentage).HasColumnType("decimal(9, 4)");
            entity.Property(e => e.VariantName).HasMaxLength(250);
            entity.Property(e => e.VariantNameBn).HasMaxLength(250);
        });

        modelBuilder.Entity<OrderStatusHistory>(entity =>
        {
            entity.HasKey(e => e.HistoryId);

            entity.ToTable("OrderStatusHistory");

            entity.HasIndex(e => new { e.AccountId, e.HeaderId, e.CreatedAt }, "IX_OrderStatusHistory_Header");

            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.Remarks).HasMaxLength(250);
        });

        modelBuilder.Entity<Payment>(entity =>
        {
            entity.ToTable("Payment");

            entity.HasIndex(e => new { e.AccountId, e.OrderHeaderId }, "IX_Payment_Order");

            entity.HasIndex(e => new { e.Provider, e.ProviderReference }, "IX_Payment_ProviderReference");

            entity.Property(e => e.Amount).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.PaidAmount).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.PaidAt).HasPrecision(3);
            entity.Property(e => e.Provider).HasMaxLength(30);
            entity.Property(e => e.ProviderReference).HasMaxLength(100);
            entity.Property(e => e.RefundedAmount).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.Status).HasDefaultValue((byte)1);
            entity.Property(e => e.UpdatedAt).HasPrecision(3);
        });

        modelBuilder.Entity<PaymentTransaction>(entity =>
        {
            entity.HasKey(e => e.TransactionId);

            entity.ToTable("PaymentTransaction");

            entity.HasIndex(e => new { e.AccountId, e.PaymentId }, "IX_PaymentTransaction_Payment");

            entity.HasIndex(e => new { e.Provider, e.ProviderTransactionId }, "UQ_PaymentTransaction_Provider").IsUnique();

            entity.Property(e => e.Amount).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.Provider).HasMaxLength(30);
            entity.Property(e => e.ProviderTransactionId).HasMaxLength(100);
        });

        modelBuilder.Entity<Permission>(entity =>
        {
            entity.ToTable("Permission");

            entity.HasIndex(e => e.Module, "IX_Permission_Module").HasFilter("([IsDeleted]=(0))");

            entity.HasIndex(e => e.PermissionCode, "UQ_Permission_Code")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.Module).HasMaxLength(50);
            entity.Property(e => e.Name).HasMaxLength(200);
            entity.Property(e => e.NameBn).HasMaxLength(200);
            entity.Property(e => e.PermissionCode).HasMaxLength(100);
            entity.Property(e => e.UpdatedAt).HasPrecision(3);
        });

        modelBuilder.Entity<ProductSourceCache>(entity =>
        {
            entity.ToTable("ProductSourceCache");

            entity.HasIndex(e => new { e.BarcodeKey, e.Source }, "UX_ProductSourceCache_Barcode_Source").IsUnique();

            entity.Property(e => e.BarcodeKey)
                .HasMaxLength(14)
                .IsUnicode(false);
            entity.Property(e => e.Brand).HasMaxLength(150);
            entity.Property(e => e.Category).HasMaxLength(200);
            entity.Property(e => e.FetchedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.ImageUrl).HasMaxLength(600);
            entity.Property(e => e.Name).HasMaxLength(300);
            entity.Property(e => e.NameLanguage)
                .HasMaxLength(10)
                .IsUnicode(false);
            entity.Property(e => e.Quantity).HasMaxLength(60);
            entity.Property(e => e.Source)
                .HasMaxLength(30)
                .IsUnicode(false);
        });

        modelBuilder.Entity<Promotion>(entity =>
        {
            entity.ToTable("Promotion");

            entity.HasIndex(e => new { e.AccountId, e.BranchId }, "IX_Promotion_Account_Active").HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.DiscountValue).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.EndsAt).HasPrecision(3);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.Name).HasMaxLength(200);
            entity.Property(e => e.NameBn).HasMaxLength(200);
            entity.Property(e => e.StartsAt).HasPrecision(3);
            entity.Property(e => e.UpdatedAt).HasPrecision(3);
        });

        modelBuilder.Entity<PromotionItem>(entity =>
        {
            entity.ToTable("PromotionItem");

            entity.HasIndex(e => new { e.AccountId, e.ItemId }, "IX_PromotionItem_Item");

            entity.HasIndex(e => new { e.AccountId, e.PromotionId }, "IX_PromotionItem_Promotion");

            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
        });

        modelBuilder.Entity<PurchaseHeader>(entity =>
        {
            entity.HasKey(e => e.HeaderId);

            entity.ToTable("PurchaseHeader");

            entity.HasIndex(e => new { e.AccountId, e.BranchId, e.PurchaseDate }, "IX_PurchaseHeader_Date").HasFilter("([IsDeleted]=(0))");

            entity.HasIndex(e => new { e.AccountId, e.PurchaseNo }, "UQ_PurchaseHeader_No").IsUnique();

            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.DiscountAmount).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.PaidAmount).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.PaymentStatus).HasDefaultValue((byte)1);
            entity.Property(e => e.PostedAt).HasPrecision(3);
            entity.Property(e => e.PurchaseDate)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.PurchaseNo).HasMaxLength(50);
            entity.Property(e => e.Remarks).HasMaxLength(500);
            entity.Property(e => e.Status).HasDefaultValue((byte)1);
            entity.Property(e => e.SubTotal).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.SupplierInvoiceNo).HasMaxLength(50);
            entity.Property(e => e.TaxAmount).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.TotalAmount).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.UpdatedAt).HasPrecision(3);
        });

        modelBuilder.Entity<PurchaseRow>(entity =>
        {
            entity.HasKey(e => e.RowId);

            entity.ToTable("PurchaseRow");

            entity.HasIndex(e => new { e.AccountId, e.HeaderId }, "IX_PurchaseRow_Header");

            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.DiscountAmount).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.LineTotal).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.Quantity).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.Rate).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.TaxAmount).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.TaxPercentage).HasColumnType("decimal(9, 4)");
        });

        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.ToTable("RefreshToken");

            entity.HasIndex(e => new { e.AccountId, e.UserId }, "IX_RefreshToken_Account_User");

            entity.HasIndex(e => e.ExpiresAt, "IX_RefreshToken_ExpiresAt");

            entity.HasIndex(e => e.TokenHash, "UQ_RefreshToken_TokenHash").IsUnique();

            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.CreatedByIp).HasMaxLength(64);
            entity.Property(e => e.ExpiresAt).HasPrecision(3);
            entity.Property(e => e.ReplacedByTokenHash).HasMaxLength(200);
            entity.Property(e => e.RevokedAt).HasPrecision(3);
            entity.Property(e => e.RevokedByIp).HasMaxLength(64);
            entity.Property(e => e.TokenHash).HasMaxLength(200);
        });

        modelBuilder.Entity<Role>(entity =>
        {
            entity.ToTable("Role");

            entity.HasIndex(e => new { e.AccountId, e.RoleCode }, "UQ_Role_Account_Code")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.Name).HasMaxLength(200);
            entity.Property(e => e.NameBn).HasMaxLength(200);
            entity.Property(e => e.RoleCode).HasMaxLength(50);
            entity.Property(e => e.UpdatedAt).HasPrecision(3);
        });

        modelBuilder.Entity<RolePermission>(entity =>
        {
            entity.ToTable("RolePermission");

            entity.HasIndex(e => new { e.AccountId, e.RoleId }, "IX_RolePermission_Account_Role").HasFilter("([IsDeleted]=(0))");

            entity.HasIndex(e => new { e.AccountId, e.RoleId, e.PermissionId }, "UQ_RolePermission_Role_Permission")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.UpdatedAt).HasPrecision(3);
        });

        modelBuilder.Entity<Supplier>(entity =>
        {
            entity.ToTable("Supplier");

            entity.HasIndex(e => new { e.AccountId, e.Code }, "UQ_Supplier_Account_Code")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.Address).HasMaxLength(500);
            entity.Property(e => e.Balance).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.Code).HasMaxLength(50);
            entity.Property(e => e.ContactName).HasMaxLength(150);
            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.Email).HasMaxLength(256);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.Name).HasMaxLength(200);
            entity.Property(e => e.NameBn).HasMaxLength(200);
            entity.Property(e => e.Phone).HasMaxLength(30);
            entity.Property(e => e.UpdatedAt).HasPrecision(3);
        });

        modelBuilder.Entity<Unit>(entity =>
        {
            entity.ToTable("Unit");

            entity.HasIndex(e => new { e.AccountId, e.Name }, "IX_Unit_Account_Name").HasFilter("([IsDeleted]=(0))");

            entity.HasIndex(e => new { e.AccountId, e.ShortName }, "UQ_Unit_Account_ShortName")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.Name).HasMaxLength(100);
            entity.Property(e => e.NameBn).HasMaxLength(100);
            entity.Property(e => e.ShortName).HasMaxLength(20);
            entity.Property(e => e.ShortNameBn).HasMaxLength(20);
            entity.Property(e => e.UpdatedAt).HasPrecision(3);
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("User");

            entity.HasIndex(e => new { e.AccountId, e.UserType }, "IX_User_Account_UserType").HasFilter("([IsDeleted]=(0))");

            entity.HasIndex(e => new { e.AccountId, e.Email }, "UQ_User_Account_Email")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0) AND [Email] IS NOT NULL)");

            entity.HasIndex(e => new { e.AccountId, e.Phone }, "UQ_User_Account_Phone")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0) AND [Phone] IS NOT NULL)");

            entity.HasIndex(e => new { e.AccountId, e.UserName }, "UQ_User_Account_UserName")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.Email).HasMaxLength(256);
            entity.Property(e => e.FullName).HasMaxLength(200);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.LastLoginAt).HasPrecision(3);
            entity.Property(e => e.LockoutEndAt).HasPrecision(3);
            entity.Property(e => e.PasswordHash).HasMaxLength(500);
            entity.Property(e => e.Phone).HasMaxLength(30);
            entity.Property(e => e.SecurityStamp).HasDefaultValueSql("(newid())");
            entity.Property(e => e.UpdatedAt).HasPrecision(3);
            entity.Property(e => e.UserName).HasMaxLength(100);
        });

        modelBuilder.Entity<UserBranch>(entity =>
        {
            entity.ToTable("UserBranch");

            entity.HasIndex(e => new { e.AccountId, e.UserId }, "IX_UserBranch_Account_User").HasFilter("([IsDeleted]=(0))");

            entity.HasIndex(e => new { e.AccountId, e.UserId, e.BranchId }, "UQ_UserBranch_User_Branch")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.UpdatedAt).HasPrecision(3);
        });

        modelBuilder.Entity<UserRole>(entity =>
        {
            entity.ToTable("UserRole");

            entity.HasIndex(e => new { e.AccountId, e.RoleId }, "IX_UserRole_Account_Role").HasFilter("([IsDeleted]=(0))");

            entity.HasIndex(e => new { e.AccountId, e.UserId }, "IX_UserRole_Account_User").HasFilter("([IsDeleted]=(0))");

            entity.HasIndex(e => new { e.AccountId, e.UserId, e.RoleId }, "UQ_UserRole_User_Role")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.UpdatedAt).HasPrecision(3);
        });

        modelBuilder.Entity<VerificationCode>(entity =>
        {
            entity.HasKey(e => e.CodeId);

            entity.ToTable("VerificationCode");

            entity.HasIndex(e => new { e.AccountId, e.UserId, e.Channel }, "IX_VerificationCode_User");

            entity.Property(e => e.Code).HasMaxLength(10);
            entity.Property(e => e.ConsumedAt).HasPrecision(3);
            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.ExpiresAt).HasPrecision(3);
            entity.Property(e => e.Target).HasMaxLength(256);
        });

        modelBuilder.Entity<Warehouse>(entity =>
        {
            entity.ToTable("Warehouse");

            entity.HasIndex(e => new { e.AccountId, e.BranchId }, "IX_Warehouse_Account_Branch").HasFilter("([IsDeleted]=(0))");

            entity.HasIndex(e => new { e.AccountId, e.WarehouseCode }, "UQ_Warehouse_Account_Code")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.AddressLine1).HasMaxLength(250);
            entity.Property(e => e.AddressLine2).HasMaxLength(250);
            entity.Property(e => e.City).HasMaxLength(100);
            entity.Property(e => e.CountryCode)
                .HasMaxLength(2)
                .IsUnicode(false)
                .IsFixedLength();
            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.Name).HasMaxLength(200);
            entity.Property(e => e.NameBn).HasMaxLength(200);
            entity.Property(e => e.PostalCode).HasMaxLength(20);
            entity.Property(e => e.State).HasMaxLength(100);
            entity.Property(e => e.UpdatedAt).HasPrecision(3);
            entity.Property(e => e.WarehouseCode).HasMaxLength(50);
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
