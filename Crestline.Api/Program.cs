using Crestline.Core.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<AwsOptions>(
    builder.Configuration.GetSection(AwsOptions.SectionName));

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

var app = builder.Build();

app.UseCors("ViteDev");

app.MapGet("/api/health", () =>
    Results.Ok(new
    {
        status = "ok",
        service = "crestline-api",
        timestamp = DateTimeOffset.UtcNow
    }))
    .WithName("GetHealth");

app.Run();
