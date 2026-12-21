/** Cliente HTTP mínimo. Las llamadas van a /api, que Vite redirige al backend en desarrollo. */
export async function api<T>(ruta: string, opciones?: RequestInit): Promise<T> {
  const respuesta = await fetch(`/api${ruta}`, {
    headers: { 'Content-Type': 'application/json' },
    credentials: 'include',
    ...opciones,
  })
  if (!respuesta.ok) {
    throw new Error(`Error ${respuesta.status} en ${ruta}`)
  }
  return respuesta.json() as Promise<T>
}
