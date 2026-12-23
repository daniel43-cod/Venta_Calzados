/**
 * Caché del service worker con las últimas lecturas de la API (para consultar sin conexión).
 * Lo comparten la configuración de la PWA y el cierre de sesión, que la vacía para no dejar datos en el equipo.
 */
export const CACHE_LECTURAS_API = 'api-lecturas'

export async function borrarLecturasGuardadas(): Promise<void> {
  if ('caches' in globalThis) {
    await caches.delete(CACHE_LECTURAS_API)
  }
}
