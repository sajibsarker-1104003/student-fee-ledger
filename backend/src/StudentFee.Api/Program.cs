using Microsoft.AspNetCore.Mvc;
using Serilog;
using StudentFee.Api.Contracts;
using StudentFee.Api.Middleware;
using StudentFee.Application;
using StudentFee.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((_, cfg) => cfg.WriteTo.Console());

// Backend must listen on http://localhost:8080 (override with ASPNETCORE_URLS, e.g. in Docker)
builder.WebHost.UseUrls(builder.Configuration["ASPNETCORE_URLS"] ?? "http://localhost:8080");

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddControllers().ConfigureApiBehaviorOptions(o =>
{
    // Same JSON error shape for malformed requests: { code, message }
    o.InvalidModelStateResponseFactory = ctx =>
    {
        var msg = ctx.ModelState.Values
            .SelectMany(v => v.Errors)
            .Select(e => e.ErrorMessage)
            .FirstOrDefault(m => !string.IsNullOrWhiteSpace(m) && !m.Contains("JSON", StringComparison.OrdinalIgnoreCase))
            ?? "The request is not valid. Please check the values and try again.";
        return new BadRequestObjectResult(new ErrorResponse("validation_error", msg));
    };
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var origins = (builder.Configuration["CORS_ORIGINS"] ?? "*")
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
{
    if (origins.Contains("*")) p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
    else p.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod();
}));

var app = builder.Build();

app.UseSerilogRequestLogging();
app.UseCors();
app.UseMiddleware<ExceptionHandlingMiddleware>();

app.UseSwagger();
app.UseSwaggerUI();

app.MapControllers();
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

await app.Services.InitializeDatabaseAsync();
app.Run();
