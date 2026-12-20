namespace ECommerceSaaS.Shared.Constants;

public static class PermissionCodes
{
    public const string AccountRead = "account.read";
    public const string AccountUpdate = "account.update";
    public const string AccountDelete = "account.delete";

    public const string BranchRead = "branch.read";
    public const string BranchCreate = "branch.create";
    public const string BranchUpdate = "branch.update";
    public const string BranchDelete = "branch.delete";

    public const string WarehouseRead = "warehouse.read";
    public const string WarehouseCreate = "warehouse.create";
    public const string WarehouseUpdate = "warehouse.update";
    public const string WarehouseDelete = "warehouse.delete";

    public const string UserRead = "user.read";
    public const string UserCreate = "user.create";
    public const string UserUpdate = "user.update";
    public const string UserDelete = "user.delete";
    public const string UserAssignBranch = "user.assign-branch";
    public const string UserAssignRole = "user.assign-role";

    public const string RoleRead = "role.read";
    public const string RoleCreate = "role.create";
    public const string RoleUpdate = "role.update";
    public const string RoleDelete = "role.delete";


    public const string CategoryRead = "category.read";
    public const string CategoryCreate = "category.create";
    public const string CategoryUpdate = "category.update";
    public const string CategoryDelete = "category.delete";

    public const string BrandRead = "brand.read";
    public const string BrandCreate = "brand.create";
    public const string BrandUpdate = "brand.update";
    public const string BrandDelete = "brand.delete";

    public const string UnitRead = "unit.read";
    public const string UnitCreate = "unit.create";
    public const string UnitUpdate = "unit.update";
    public const string UnitDelete = "unit.delete";

    public const string ItemRead = "item.read";
    public const string ItemCreate = "item.create";
    public const string ItemUpdate = "item.update";
    public const string ItemDelete = "item.delete";

    public const string ItemPrice = "item.price";
}

public static class CommercePermissions
{
    public const string StockRead = "stock.read";
    public const string InventoryRead = "inventory.read";
    public const string InventoryPost = "inventory.post";
    public const string InventoryAdjust = "inventory.adjust";

    public const string SupplierRead = "supplier.read";
    public const string SupplierManage = "supplier.manage";
    public const string PurchaseRead = "purchase.read";
    public const string PurchaseCreate = "purchase.create";
    public const string PurchasePost = "purchase.post";

    public const string CustomerRead = "customer.read";
    public const string CustomerManage = "customer.manage";

    public const string OrderRead = "order.read";
    public const string OrderUpdate = "order.update";
    public const string OrderCancel = "order.cancel";

    public const string DeliveryRead = "delivery.read";
    public const string DeliveryUpdate = "delivery.update";

    public const string PaymentRead = "payment.read";
    public const string PaymentConfirm = "payment.confirm";

    public const string CouponRead = "coupon.read";
    public const string CouponManage = "coupon.manage";

    public const string ReportRead = "report.read";
}
