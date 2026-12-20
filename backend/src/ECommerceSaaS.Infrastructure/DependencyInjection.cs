using ECommerceSaaS.Application.Interfaces.Repositories;
using ECommerceSaaS.Application.Interfaces.Services;
using ECommerceSaaS.Application.ScanEngine;
using ECommerceSaaS.Infrastructure.Files;
using ECommerceSaaS.Infrastructure.Generated;
using ECommerceSaaS.Infrastructure.Images;
using ECommerceSaaS.Infrastructure.Mail;
using ECommerceSaaS.Infrastructure.Payments;
using ECommerceSaaS.Infrastructure.Push;
using ECommerceSaaS.Infrastructure.Repositories;
using ECommerceSaaS.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ECommerceSaaS.Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// The free serverless database takes up to a minute to resume from its idle pause, and the
    /// default 15-second login timeout gives up long before that - every first write after a quiet
    /// hour failed with "an error occurred using the connection". Waiting through the resume is the
    /// whole difference between an order and an error.
    /// </summary>
    private static string PatientConnection(string connectionString)
    {
        var builder = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(connectionString);
        if (builder.ConnectTimeout < 120) builder.ConnectTimeout = 120;
        if (builder.ConnectRetryCount < 3) builder.ConnectRetryCount = 3;
        if (builder.ConnectRetryInterval < 10) builder.ConnectRetryInterval = 10;
        return builder.ConnectionString;
    }

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString, JwtOptions jwtOptions, MockPaymentOptions mockPaymentOptions, MailOptions mailOptions, PushOptions pushOptions, CloudinaryOptions cloudinaryOptions)
    {
        services.AddSingleton(mailOptions);
        services.AddSingleton(pushOptions);
        services.AddSingleton(cloudinaryOptions);
        services.AddDbContext<AppDbContext>(options => options.UseSqlServer(PatientConnection(connectionString)));

        services.AddSingleton(jwtOptions);
        services.AddSingleton<IJwtTokenGenerator, JwtTokenGenerator>();
        services.AddSingleton<IPasswordHasher, IdentityPasswordHasher>();

        if (mailOptions.IsConfigured)
        {
            services.AddSingleton<IVerificationSender, SmtpVerificationSender>();
        }
        else
        {
            services.AddSingleton<IVerificationSender, LoggingVerificationSender>();
        }

        if (pushOptions.IsConfigured)
        {
            services.AddSingleton<IPushSender, FirebasePushSender>();
        }
        else
        {
            services.AddSingleton<IPushSender, LoggingPushSender>();
        }

        services.AddHttpClient<IGoogleTokenVerifier, GoogleTokenVerifier>(client => client.Timeout = TimeSpan.FromSeconds(10));

        services.AddScoped<IAccountRepository, AccountRepository>();
        services.AddScoped<IBranchRepository, BranchRepository>();
        services.AddScoped<IWarehouseRepository, WarehouseRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRoleRepository, RoleRepository>();
        services.AddScoped<IPermissionRepository, PermissionRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IDeviceTokenRepository, DeviceTokenRepository>();

        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<IBrandRepository, BrandRepository>();
        services.AddScoped<IUnitRepository, UnitRepository>();
        services.AddScoped<IItemRepository, ItemRepository>();
        services.AddScoped<IItemScanRepository, ItemScanRepository>();
        services.AddScoped<IPricingRepository, PricingRepository>();
        services.AddScoped<IPriceHistoryRepository, PriceHistoryRepository>();
        services.AddSingleton<ISpreadsheet, ClosedXmlSpreadsheet>();
        services.AddSingleton<IInvoiceRenderer, QuestPdfInvoiceRenderer>();
        services.AddSingleton<IMailSender, SmtpMailSender>();
        services.AddHttpClient<IPublicTranslator, MyMemoryTranslator>(client => client.Timeout = TimeSpan.FromSeconds(5));

        if (cloudinaryOptions.IsConfigured)
        {
            services.AddHttpClient<IImageStore, CloudinaryImageStore>(client => client.Timeout = TimeSpan.FromSeconds(60));
        }
        else
        {
            services.AddSingleton<IImageStore, NoImageStore>();
        }

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<INumberSeriesRepository, NumberSeriesRepository>();
        services.AddScoped<IStockRepository, StockRepository>();
        services.AddScoped<IInventoryRepository, InventoryRepository>();
        services.AddScoped<ISupplierRepository, SupplierRepository>();
        services.AddScoped<IPurchaseRepository, PurchaseRepository>();
        services.AddScoped<ICustomerRepository, CustomerRepository>();
        services.AddScoped<ICatalogLookupRepository, CatalogLookupRepository>();
        services.AddScoped<ICartRepository, CartRepository>();
        services.AddScoped<ICouponRepository, CouponRepository>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IPaymentRepository, PaymentRepository>();
        services.AddScoped<IDeliveryRepository, DeliveryRepository>();
        services.AddScoped<IReportRepository, ReportRepository>();

        services.AddSingleton(mockPaymentOptions);
        services.AddSingleton<IPaymentProvider, CashPaymentProvider>();
        services.AddSingleton<IPaymentProvider, MockPaymentProvider>();

        return services;
    }
}
