using ECommerceSaaS.Api.Authorization;
using ECommerceSaaS.Application.Interfaces.Services;
using ECommerceSaaS.Application.Models;
using ECommerceSaaS.Application.ScanEngine;
using ECommerceSaaS.Application.Services;
using ECommerceSaaS.Application.Validators;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;

namespace ECommerceSaaS.Api.Configuration;

public static class ServiceRegistration
{
    public static IServiceCollection AddApplication(this IServiceCollection services, AuthOptions authOptions, PaymentOptions paymentOptions)
    {
        services.AddSingleton(authOptions);
        services.AddSingleton(paymentOptions);
        services.AddSingleton(TimeProvider.System);

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<ITenantContextService, TenantContextService>();
        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<IBranchService, BranchService>();
        services.AddScoped<IWarehouseService, WarehouseService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IRoleService, RoleService>();

        services.AddScoped<IPricingService, PricingService>();
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<IBrandService, BrandService>();
        services.AddScoped<IUnitService, UnitService>();
        services.AddScoped<IItemService, ItemService>();
        services.AddScoped<IItemScanService, ItemScanService>();
        services.AddScoped<IProductSourceLookup, ProductSourceLookup>();
        services.AddScoped<ProductEvidence>();
        services.AddScoped<IItemCheckService, ItemCheckService>();
        services.AddScoped<IImportService, ImportService>();
        services.AddSingleton<ITranslationService, TranslationService>();

        services.AddScoped<IInventoryService, InventoryService>();
        services.AddScoped<IStockService, StockService>();
        services.AddScoped<ISupplierService, SupplierService>();
        services.AddScoped<IPurchaseService, PurchaseService>();
        services.AddScoped<CustomerService>();
        services.AddScoped<ICustomerService>(sp => sp.GetRequiredService<CustomerService>());
        services.AddScoped<CouponService>();
        services.AddScoped<ICouponService>(sp => sp.GetRequiredService<CouponService>());
        services.AddScoped<CartPricer>();
        services.AddScoped<CartService>();
        services.AddScoped<ICartService>(sp => sp.GetRequiredService<CartService>());
        services.AddScoped<OrderService>();
        services.AddScoped<IOrderService>(sp => sp.GetRequiredService<OrderService>());
        services.AddScoped<IPaymentService, PaymentService>();
        services.AddScoped<IDeliveryService, DeliveryService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IShopService, ShopService>();
        services.AddScoped<IInvoiceService, InvoiceService>();
        services.AddSingleton<InvoiceMailQueue>();
        services.AddSingleton<IInvoiceMailQueue>(sp => sp.GetRequiredService<InvoiceMailQueue>());
        services.AddHostedService<InvoiceMailWorker>();
        services.AddScoped<IPushService, PushService>();

        services.AddValidatorsFromAssemblyContaining<LoginRequestValidator>();

        services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
        services.AddSingleton<IAuthorizationHandler, PermissionAuthorizationHandler>();

        return services;
    }
}
