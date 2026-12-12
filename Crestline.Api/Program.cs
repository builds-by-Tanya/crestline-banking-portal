using System.Text;
using System.Threading.RateLimiting;
using Amazon;
using Amazon.S3;
using Amazon.SimpleEmail;
using Amazon.SimpleNotificationService;
using Crestline.Api.Middleware;
using Crestline.Api.Services;
using Crestline.Core.Interfaces;
using Crestline.Core.Options;
using Crestline.Infrastructure.Persistence;
using Crestline.Infrastructure.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<AwsOptions>(
    builder.Configuration.GetSection(AwsOptions.SectionName));
builder.Services.Configure<AiAssistantOptions>(
    builder.Configuration.GetSection(AiAssistantOptions.SectionName));
builder.Services.Configure<JwtOptions>(
    builder.Configuration.GetSection(JwtOptions.SectionName));
builder.Services.Configure<EmailPolicyOptions>(
    builder.Configuration.GetSection(EmailPolicyOptions.SectionName));

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Host=localhost;Port=5432;Database=crestline;Username=crestline_app;Password=crestline_dev_password";

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.AddSingleton<IDomainDnsChecker, DnsDomainChecker>();
builder.Services.AddSingleton<IEmailDomainValidator, EmailDomainValidator>();
builder.Services.AddScoped<ITokenService, JwtTokenService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IProfileService, ProfileService>();
builder.Services.AddScoped<IBankingProductService, BankingProductService>();
builder.Services.AddScoped<IApplicationService, ApplicationService>();
builder.Services.AddScoped<IKycService, KycService>();
builder.Services.AddScoped<IApplicationReviewService, ApplicationReviewService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<ISupportTicketService, SupportTicketService>();
var aiOptions = builder.Configuration.GetSection(AiAssistantOptions.SectionName).Get<AiAssistantOptions>() ?? new AiAssistantOptions();

builder.Services.AddSingleton<LocalSupportAiFallbackService>();
builder.Services.AddSingleton<ISentimentAnalyzer, VaderSentimentAnalyzer>();
builder.Services.AddHttpClient<FreeTierLlmReasoningClient>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(25);
});

var useRemoteLlm = !string.IsNullOrWhiteSpace(aiOptions.ApiKey) &&
    !string.Equals(aiOptions.Provider?.Trim(), "Local", StringComparison.OrdinalIgnoreCase);

if (useRemoteLlm)
{
    builder.Services.AddScoped<ITicketReasoningClient>(sp => sp.GetRequiredService<FreeTierLlmReasoningClient>());
}
else
{
    builder.Services.AddSingleton<ITicketReasoningClient>(sp => sp.GetRequiredService<LocalSupportAiFallbackService>());
}

builder.Services.AddScoped<ISupportAiAssistantService>(sp => new SupportAiAssistantService(
    sp.GetRequiredService<AppDbContext>(),
    sp.GetRequiredService<ISentimentAnalyzer>(),
    sp.GetRequiredService<ITicketReasoningClient>(),
    sp.GetRequiredService<LocalSupportAiFallbackService>(),
    aiOptions.FallbackToLocalOnError || builder.Environment.IsDevelopment(),
    sp.GetRequiredService<ILogger<SupportAiAssistantService>>()));

var awsOptions = builder.Configuration.GetSection(AwsOptions.SectionName).Get<AwsOptions>() ?? new AwsOptions();
var awsRegion = RegionEndpoint.GetBySystemName(
    string.IsNullOrWhiteSpace(awsOptions.Region) ? "us-east-1" : awsOptions.Region);

if (awsOptions.UseLocalStorageFallback)
{
    var localRoot = Path.Combine(builder.Environment.ContentRootPath, "local-kyc-storage");
    builder.Services.AddSingleton<IKycStorageService>(new LocalFileKycStorageService(localRoot));
}
else
{
    builder.Services.AddSingleton<IAmazonS3>(_ => new AmazonS3Client(awsRegion));
    builder.Services.AddScoped<IKycStorageService, S3KycStorageService>();
}

if (awsOptions.UseLocalNotificationFallback)
{
    builder.Services.AddScoped<IExternalNotificationSender, LocalLoggingNotificationSender>();
}
else
{
    builder.Services.AddSingleton<IAmazonSimpleEmailService>(_ => new AmazonSimpleEmailServiceClient(awsRegion));
    builder.Services.AddSingleton<IAmazonSimpleNotificationService>(_ => new AmazonSimpleNotificationServiceClient(awsRegion));
    builder.Services.AddScoped<IExternalNotificationSender, AwsNotificationSender>();
}

var jwtOptions = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
var signingKey = string.IsNullOrWhiteSpace(jwtOptions.SigningKey)
    ? "crestline-dev-only-fallback-signing-key-32chars"
    : jwtOptions.SigningKey;

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidAudience = jwtOptions.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey))
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, cancellationToken) =>
    {
        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status429TooManyRequests,
            Title = "Too Many Requests",
            Detail = "Rate limit exceeded for authentication requests. Try again shortly.",
            Instance = context.HttpContext.Request.Path
        };
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        await context.HttpContext.Response.WriteAsJsonAsync(problem, cancellationToken);
    };

    options.AddPolicy("auth-fixed", httpContext =>
    {
        var clientIp = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return RateLimitPartition.GetFixedWindowLimiter(
            clientIp,
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            });
    });
});

var configuredOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>();
var allowedOrigins = configuredOrigins is { Length: > 0 }
    ? configuredOrigins
    : ["http://localhost:5173", "http://127.0.0.1:5173"];

builder.Services.AddCors(options =>
{
    options.AddPolicy("ConfiguredCors", policy =>
    {
        policy
            .WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Crestline Banking API",
        Version = "v1"
    });

    var bearerScheme = new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Description = "Enter JWT Bearer token",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Reference = new OpenApiReference
        {
            Type = ReferenceType.SecurityScheme,
            Id = "Bearer"
        }
    };

    options.AddSecurityDefinition("Bearer", bearerScheme);
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        { bearerScheme, Array.Empty<string>() }
    });
});

var app = builder.Build();

app.UseForwardedHeaders();
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

try
{
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    if (app.Configuration.GetValue<bool>("Database:AutoMigrate"))
    {
        await db.Database.MigrateAsync();
    }

    await DatabaseSeeder.SeedBankingProductsAsync(db);

    if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Seed:EnableOnStartup"))
    {
        var seedPassword = app.Configuration["Seed:DefaultPassword"];
        if (!string.IsNullOrWhiteSpace(seedPassword))
        {
            await DatabaseSeeder.SeedDemoUsersAsync(db, seedPassword);
            await DatabaseSeeder.SeedSampleTicketsAsync(db, seedPassword);
        }
    }
}
catch (Exception ex)
{
    app.Logger.LogWarning(ex, "Skipped startup database migration/seeding; database is not reachable yet.");
}

app.UseCors("ConfiguredCors");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/api/health", async (AppDbContext dbContext, CancellationToken cancellationToken) =>
{
    bool dbConnected;
    try
    {
        dbConnected = await dbContext.Database.CanConnectAsync(cancellationToken);
    }
    catch
    {
        dbConnected = false;
    }

    var payload = new
    {
        status = dbConnected ? "ok" : "degraded",
        service = "crestline-api",
        database = dbConnected ? "connected" : "unreachable",
        timestamp = DateTimeOffset.UtcNow
    };

    return Results.Json(payload, statusCode: dbConnected ? StatusCodes.Status200OK : StatusCodes.Status503ServiceUnavailable);
})
.WithName("GetHealth");

app.MapControllers();

app.Run();
