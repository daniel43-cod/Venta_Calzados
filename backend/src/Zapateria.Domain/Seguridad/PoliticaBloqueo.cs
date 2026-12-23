namespace Zapateria.Domain.Seguridad;

/// <summary>Cuántos intentos fallidos se toleran y cuánto dura el bloqueo. Los valores vienen de configuración.</summary>
public sealed record PoliticaBloqueo(int IntentosMaximos, TimeSpan Duracion);
