export const RUTA_PANEL = '/admin'

/**
 * A dónde volver después de iniciar sesión. Solo se aceptan rutas internas del panel:
 * así un enlace manipulado no puede mandar a la persona a otro sitio (redirección abierta).
 */
export function destinoSeguro(estado: unknown): string {
  const desde = (estado as { desde?: unknown } | null)?.desde
  return typeof desde === 'string' && desde.startsWith(`${RUTA_PANEL}/`) ? desde : RUTA_PANEL
}
