using System.Text;
using Amazon;
using Amazon.BedrockRuntime;
using Amazon.Comprehend;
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
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<AwsOptions>(
    builder.Configuration.GetSection(AwsOptions.SectionName));
builder.Services.Configure<JwtOptions>(
    builder.Configuration.GetSection(JwtOptions.SectionName));

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Host=localhost;Port=5432;Database=crestline;Username=crestline_app;Password=crestline_dev_password";

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.AddScoped<ITokenService, JwtTokenService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IProfileService, ProfileService>();
builder.Services.AddScoped<IBankingProductService, BankingProductService>();
builder.Services.AddScoped<IApplicationService, ApplicationService>();
builder.Services.AddScoped<IKycService, KycService>();
builder.Services.AddScoped<IApplicationReviewService, ApplicationReviewService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<ISupportTicketService, SupportTicketService>();
builder.Services.AddScoped<ISupportAiAssistantService, SupportAiAssistantService>();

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

if (awsOptions.UseLocalAiFallback)
{
    builder.Services.AddSingleton<LocalSupportAiFallbackService>();
    builder.Services.AddSingleton<ISentimentAnalyzer>(sp => sp.GetRequiredService<LocalSupportAiFallbackService>());
    builder.Services.AddSingleton<ITicketReasoningClient>(sp => sp.GetRequiredService<LocalSupportAiFallbackService>());
}
else
{
    builder.Services.AddSingleton<IAmazonComprehend>(_ => new AmazonComprehendClient(awsRegion));
    builder.Services.AddSingleton<IAmazonBedrockRuntime>(_ => new AmazonBedrockRuntimeClient(awsRegion));
    builder.Services.AddScoped<ISentimentAnalyzer, ComprehendSentimentAnalyzer>();
    builder.Services.AddScoped<ITicketReasoningClient, BedrockTicketReasoningClient>();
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

builder.Services.AddCors(options =>
{
    options.AddPolicy("ViteDev", policy =>
    {
        policy
            .WithOrigins("http://localhost:5173", "http://127.0.0.1:5173")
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

    await DatabaseSeeder.SeedBankingProductsAsync(db);

    if (app.Environment.IsDevelopment())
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
    app.Logger.LogWarning(ex, "Skipped startup seeding; database is not reachable yet.");
}

app.UseCors("ViteDev");
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/api/health", () =>
    Results.Ok(new
    {
        status = "ok",
        service = "crestline-api",
        timestamp = DateTimeOffset.UtcNow
    }))
    .WithName("GetHealth");

app.MapControllers();

app.Run();
