using Scalar.AspNetCore;
using Serilog;
using Zapateria.Application;
using Zapateria.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, config) => config
    .ReadFrom.Configuration(context.Configuration)
    .WriteTo.Console());

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

// Pendiente (entrega 0): autenticación JWT, políticas por permiso y siembra de permisos.

var app = builder.Build();

app.UseExceptionHandler();
app.UseSerilogRequestLogging();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();               // /openapi/v1.json
    app.MapScalarApiReference();    // /scalar: documentación interactiva de la API
}

app.MapGet("/api/salud", () => Results.Ok(new { estado = "ok" }));
app.MapControllers();

app.Run();
