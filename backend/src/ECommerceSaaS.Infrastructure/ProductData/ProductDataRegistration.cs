using System.Net;
using System.Net.Sockets;
using ECommerceSaaS.Application.ScanEngine;
using ECommerceSaaS.Infrastructure.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace ECommerceSaaS.Infrastructure.ProductData;

public static class ProductDataRegistration
{
    private const string ClientName = "product-sources";

    /// <summary>The free product databases a barcode is checked against, the cache of their answers, and the
    /// picture import. Every one is free and keyless; switched off, checks use the shop's own data only.</summary>
    public static IServiceCollection AddProductData(this IServiceCollection services, ProductSourceOptions options)
    {
        services.AddScoped<IProductSourceCache, ProductSourceCacheRepository>();

        services.AddHttpClient(ClientName, client =>
        {
            client.Timeout = TimeSpan.FromSeconds(6);
            client.DefaultRequestHeaders.UserAgent.ParseAdd(options.UserAgent);
        });

        if (options.Enabled)
        {
            services.AddScoped<IProductSource>(sp => new OpenFactsSource(Client(sp), ProductSources.OpenFoodFacts, "world.openfoodfacts.org"));
            services.AddScoped<IProductSource>(sp => new OpenFactsSource(Client(sp), ProductSources.OpenBeautyFacts, "world.openbeautyfacts.org"));
            services.AddScoped<IProductSource>(sp => new OpenFactsSource(Client(sp), ProductSources.OpenProductsFacts, "world.openproductsfacts.org"));
            services.AddScoped<IProductSource>(sp => new UpcItemDbSource(Client(sp)));
        }

        // No redirects, and the address is checked at the moment of connecting - so neither a redirect nor a
        // name that resolves differently the second time can reach a private address.
        services.AddHttpClient<IProductImageImporter, ProductImageImporter>(client =>
            {
                client.Timeout = TimeSpan.FromSeconds(20);
                client.DefaultRequestHeaders.UserAgent.ParseAdd(options.UserAgent);
            })
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                AllowAutoRedirect = false,
                ConnectCallback = async (context, ct) =>
                {
                    var addresses = await Dns.GetHostAddressesAsync(context.DnsEndPoint.Host, ct);
                    if (addresses.Length == 0 || addresses.Any(ProductImageImporter.IsPrivate))
                    {
                        throw new HttpRequestException("Picture address is not public");
                    }

                    var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
                    try
                    {
                        await socket.ConnectAsync(addresses, context.DnsEndPoint.Port, ct);
                        return new NetworkStream(socket, ownsSocket: true);
                    }
                    catch
                    {
                        socket.Dispose();
                        throw;
                    }
                },
            });

        return services;
    }

    private static HttpClient Client(IServiceProvider services) =>
        services.GetRequiredService<IHttpClientFactory>().CreateClient(ClientName);
}
