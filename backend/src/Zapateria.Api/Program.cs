using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Scalar.AspNetCore;
using Serilog;
using Zapateria.Api.Comandos;
using Zapateria.Api.Comun;
using Zapateria.Api.Seguridad;
using Zapateria.Api.Tareas;
using Zapateria.Application;
using Zapateria.Application.Abstracciones;
using Zapateria.Infrastructure;
using Zapateria.Infrastructure.Almacenamiento;
using Zapateria.Infrastructure.Persistence;

// Números y fechas de formularios y consultas se leen siempre igual ("150.50"), sin importar el idioma del servidor.
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, config) => config
    .ReadFrom.Configuration(context.Configuration)
    .WriteTo.Console());

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IUsuarioActual, UsuarioActualHttp>();
builder.Services.AddSeguridadApi(builder.Configuration);
builder.Services.AddHostedService<RevisionNocturnaInventario>();

builder.Services
    .AddControllers(opciones =>
    {
        opciones.Filters.Add<FiltroValidacion>();
        // Las reglas (y sus mensajes en español) son solo las de FluentValidation: sin esto, ASP.NET exige por su cuenta
        // los campos no anulables y responde en inglés antes de llegar a FiltroValidacion.
        opciones.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
        ErroresDeEnlace.MensajesEnEspanol(opciones.ModelBindingMessageProvider);
    })
    .ConfigureApiBehaviorOptions(opciones => opciones.InvalidModelStateResponseFactory = ErroresDeEnlace.Responder)
    .AddJsonOptions(opciones =>
        opciones.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)));
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi(opciones => opciones.AddDocumentTransformer<TransformadorSeguridadOpenApi>());

var app = builder.Build();

await app.Services.InicializarBaseDatosAsync(app.Lifetime.ApplicationStopping);

// Comando de servidor: corre, informa y termina sin levantar el servidor web.
if (ComandoRestablecerSuperadmin.SePidio(args))
{
    return await ComandoRestablecerSuperadmin.EjecutarAsync(app.Services, app.Lifetime.ApplicationStopping);
}

await app.Services.InicializarAlmacenamientoAsync(app.Lifetime.ApplicationStopping);

app.UseExceptionHandler();
app.UseStatusCodePages();   // 401/403/404 sin cuerpo también responden con ProblemDetails
app.UseEncabezadosSeguridad(app.Environment);
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseSerilogRequestLogging();
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();               // /openapi/v1.json
    app.MapScalarApiReference().AllowAnonymous();    // /scalar: documentación interactiva de la API
}

app.MapGet("/api/salud", () => Results.Ok(new { estado = "ok" })).AllowAnonymous();
app.MapControllers();

await app.RunAsync();
return 0;

/// <summary>Visible para las pruebas de integración (WebApplicationFactory).</summary>
public partial class Program;
