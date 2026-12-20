using System.Text;
using System.Text.Json;
using System.Threading.RateLimiting;
using ECommerceSaaS.Api.Caching;
using ECommerceSaaS.Api.Configuration;
using ECommerceSaaS.Api.Filters;
using ECommerceSaaS.Api.Middleware;
using ECommerceSaaS.Application.Models;
using ECommerceSaaS.Infrastructure;
using ECommerceSaaS.Infrastructure.Images;
using ECommerceSaaS.Infrastructure.Payments;
using ECommerceSaaS.Infrastructure.ProductData;
using ECommerceSaaS.Infrastructure.Push;
using ECommerceSaaS.Infrastructure.Security;
using ECommerceSaaS.Shared.Constants;
using ECommerceSaaS.Shared.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, logger) => logger
    .ReadFrom.Configuration(context.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File("logs/log-.txt", rollingInterval: RollingInterval.Day, retainedFileCountLimit: 14));


var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("ConnectionStrings:Default is not configured. Set it with dotnet user-secrets.");

var jwtOptions = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
var authOptions = builder.Configuration.GetSection(AuthOptions.SectionName).Get<AuthOptions>() ?? new AuthOptions();

if (string.IsNullOrWhiteSpace(jwtOptions.Key) || jwtOptions.Key.Length < 32)
{
    throw new InvalidOperationException("Jwt:Key is missing or too short (32 characters minimum). Set it with dotnet user-secrets.");
}

var mockPayment = new MockPaymentOptions(builder.Configuration["Payments:MockSecret"] ?? "dev-mock-payment-secret-change-me");

var mailOptions = builder.Configuration.GetSection(MailOptions.SectionName).Get<MailOptions>() ?? new MailOptions();

var pushOptions = builder.Configuration.GetSection(PushOptions.SectionName).Get<PushOptions>() ?? new PushOptions();

// Free Cloudinary as the picture store: the phone sends the photo to the API, the API signs and stores it (docs/FREE_SETUP.md).
var cloudinaryOptions = builder.Configuration.GetSection(CloudinaryOptions.SectionName).Get<CloudinaryOptions>() ?? new CloudinaryOptions();

builder.Services.AddInfrastructure(connectionString, jwtOptions, mockPayment, mailOptions, pushOptions, cloudinaryOptions);

// Free, open product databases a scanned barcode is checked against (Open Food Facts family, UPCitemdb trial).
var productSourceOptions = builder.Configuration.GetSection(ProductSourceOptions.SectionName).Get<ProductSourceOptions>() ?? new ProductSourceOptions();
builder.Services.AddProductData(productSourceOptions);
var paymentOptions = builder.Configuration.GetSection(PaymentOptions.SectionName).Get<PaymentOptions>() ?? new PaymentOptions();

builder.Services.AddApplication(authOptions, paymentOptions);

// Bodies sealed with a key the app and the API share, on top of TLS (docs/SECURITY.md).
var payloadOptions = builder.Configuration.GetSection(PayloadEncryptionOptions.SectionName).Get<PayloadEncryptionOptions>() ?? new PayloadEncryptionOptions();

if (payloadOptions.IsEnabled && payloadOptions.Key.Length < 32)
{
    throw new InvalidOperationException("PayloadEncryption:Key is too short (32 characters minimum).");
}

if (payloadOptions.Required && !payloadOptions.IsEnabled)
{
    throw new InvalidOperationException("PayloadEncryption:Required needs PayloadEncryption:Key.");
}

builder.Services.AddSingleton(payloadOptions);

// Reads answer from memory while the free-tier database sleeps; writes wake it (docs/ARCHITECTURE.md, "Instant").
builder.Services.AddSingleton<StaleCache>();
builder.Services.AddSingleton<DatabaseWaker>();
builder.Services.AddSingleton<CheckoutOnce>();

// Nothing on the wire says what server this is.
builder.WebHost.ConfigureKestrel(kestrel => kestrel.AddServerHeader = false);

builder.Services.AddControllers(options => options.Filters.Add<ValidationFilter>())
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new UtcDateTimeConverter()));

builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var errors = context.ModelState
            .Where(entry => entry.Value?.Errors.Count > 0)
            .SelectMany(entry => entry.Value!.Errors.Select(error => new ApiError(entry.Key, error.ErrorMessage)))
            .ToList();

        return new BadRequestObjectResult(ApiResponse<object>.Fail("Validation failed", errors));
    };
});

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtOptions.Issuer,
        ValidAudience = jwtOptions.Audience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Key)),
        ClockSkew = TimeSpan.FromSeconds(30),
    };

    options.Events = new JwtBearerEvents
    {
        OnChallenge = async context =>
        {
            context.HandleResponse();
            await WriteEnvelopeAsync(context.Response, StatusCodes.Status401Unauthorized, "Authentication is required");
        },
        OnForbidden = context => WriteEnvelopeAsync(context.Response, StatusCodes.Status403Forbidden, "You do not have permission to do this"),
    };
});

builder.Services.AddAuthorization();

var loginPermitLimit = builder.Configuration.GetValue("RateLimit:LoginPermitLimit", 20);
var refreshPermitLimit = builder.Configuration.GetValue("RateLimit:RefreshPermitLimit", 60);
var loginWindowMinutes = builder.Configuration.GetValue("RateLimit:WindowMinutes", 1);
var guestPermitLimit = builder.Configuration.GetValue("RateLimit:GuestPermitLimit", 300);

// Azure's front end is the one that connects to us; the phone's own address arrives in X-Forwarded-For.
// Without this every user shares the front end's address - and one sign-in counter for the whole shop.
// Only the last hop is taken: that is the one Azure appended, so a client cannot choose its own address.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.ForwardLimit = 1;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

builder.Services.AddRateLimiter(options =>
{
    // Signing in, signing up, codes: slow enough to stop guessing (and accounts lock after repeated wrong
    // passwords), loose enough for a shop full of staff on one Wi-Fi address.
    options.AddPolicy("auth", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = loginPermitLimit,
            Window = TimeSpan.FromMinutes(loginWindowMinutes),
            QueueLimit = 0,
        }));

    // Renewing a session: every open app does it every few minutes, so it must never eat into the
    // sign-in allowance above. A refresh token cannot be guessed; this only stops a runaway loop.
    options.AddPolicy("refresh", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = refreshPermitLimit,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
        }));

    // The open shelf: generous enough for a shop's worth of phones behind one mobile-network address,
    // far too slow for a script that wants the whole catalogue. Signed-in users are counted per user.
    options.AddPolicy("guest", context => RateLimitPartition.GetSlidingWindowLimiter(
        context.User.Identity?.IsAuthenticated == true
            ? $"user:{context.User.FindFirst(AppClaimTypes.AccountId)?.Value}:{context.User.FindFirst(AppClaimTypes.UserId)?.Value}"
            : $"ip:{context.Connection.RemoteIpAddress?.ToString() ?? "unknown"}",
        _ => new SlidingWindowRateLimiterOptions
        {
            PermitLimit = guestPermitLimit,
            Window = TimeSpan.FromMinutes(1),
            SegmentsPerWindow = 6,
            QueueLimit = 0,
        }));

    options.OnRejected = async (context, ct) =>
    {
        await WriteEnvelopeAsync(context.HttpContext.Response, StatusCodes.Status429TooManyRequests, "Too many attempts. Please wait a minute and try again.");
    };
});

builder.Services.AddCors(options => options.AddPolicy("dev", policy => policy
    .SetIsOriginAllowed(_ => true)
    .AllowAnyHeader()
    .AllowAnyMethod()
    // A browser on another origin (the site served from a dev static server) may only read the
    // headers listed here; without this one the client cannot tell the reply is sealed.
    .WithExposedHeaders(RequestHeaders.PayloadEncryption)));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "ECommerceSaaS API", Version = "v1" });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Paste the access token returned by /api/auth/login.",
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        [new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } }] = []
    });

    options.AddSecurityDefinition(RequestHeaders.BranchId, new OpenApiSecurityScheme
    {
        Name = RequestHeaders.BranchId,
        Type = SecuritySchemeType.ApiKey,
        In = ParameterLocation.Header,
        Description = "Optional. Act in this branch instead of your default one; refused if you do not hold it.",
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        [new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = RequestHeaders.BranchId } }] = []
    });
});

var app = builder.Build();


// First: every later step (rate limits, logs) must see the phone's own address, not Azure's front end.
app.UseForwardedHeaders();

app.UseMiddleware<SecurityHeadersMiddleware>();
// Outermost so every JSON reply, error envelopes included, leaves sealed when the client asked for that.
app.UseMiddleware<PayloadEncryptionMiddleware>();
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseMiddleware<RequestLoggingMiddleware>();

// The shop map's engine (wwwroot/maplibre) is ES modules; browsers only run them served as JavaScript.
var siteFileTypes = new FileExtensionContentTypeProvider();
siteFileTypes.Mappings[".mjs"] = "text/javascript";

app.UseDefaultFiles();
app.UseStaticFiles(new StaticFileOptions
{
    ContentTypeProvider = siteFileTypes,
    // Browsers must re-check every site file on each visit (a cheap ETag round trip, 304 when unchanged).
    // Without this Chrome guesses a lifetime from Last-Modified and keeps serving the previous build after a deploy.
    OnPrepareResponse = context => context.Context.Response.Headers.CacheControl = "no-cache",
});

app.UseRouting();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/swagger/v1/swagger.json", "ECommerceSaaS API v1"));

    app.UseCors("dev");
}

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseAuthentication();
app.UseAuthorization();

// After authentication so the guest limiter can count a signed-in user by who they are, not by address.
app.UseRateLimiter();

app.UseMiddleware<TenantContextMiddleware>();
app.UseMiddleware<CacheInvalidationMiddleware>();

app.MapControllers();

// Outside /api on purpose: unsealed, unauthenticated, never touches the database - the uptime pinger
// and the app's launch-time nudge both land here.
app.MapGet("/health", () => Results.Text("ok")).ExcludeFromDescription();
app.MapGet("/health/wake", (DatabaseWaker waker) =>
{
    var awake = waker.IsAwake;
    waker.Wake();
    return Results.Json(new { db = awake ? "awake" : "waking" });
}).ExcludeFromDescription();

if (File.Exists(Path.Combine(app.Environment.WebRootPath ?? "wwwroot", "index.html")))
{
    app.MapFallbackToFile("{*path:regex(^(?!api/|swagger).*$)}", "index.html");
}
else if (app.Environment.IsDevelopment())
{
    app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();
}

app.Run();

static async Task WriteEnvelopeAsync(HttpResponse response, int statusCode, string message)
{
    if (response.HasStarted)
    {
        return;
    }

    response.StatusCode = statusCode;
    response.ContentType = "application/json";

    var body = JsonSerializer.Serialize(ApiResponse<object>.Fail(message), new JsonSerializerOptions(JsonSerializerDefaults.Web));

    await response.WriteAsync(body);
}

public partial class Program;
