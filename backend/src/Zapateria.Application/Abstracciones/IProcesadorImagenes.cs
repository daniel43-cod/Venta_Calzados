using Zapateria.Domain.Common;

namespace Zapateria.Application.Abstracciones;

/// <summary>Una foto ya reducida y convertida a WebP, en los dos tamaños que usa el sistema.</summary>
public sealed record ImagenProcesada(byte[] Miniatura, byte[] Grande);

/// <summary>
/// Decodifica una foto (JPEG, PNG o WebP), la endereza según la orientación de la cámara, la reduce y la
/// vuelve a codificar en WebP. Al volver a codificarla se pierden los metadatos (por ejemplo, la ubicación GPS).
/// </summary>
public interface IProcesadorImagenes
{
    Resultado<ImagenProcesada> Procesar(ReadOnlyMemory<byte> original);
}
