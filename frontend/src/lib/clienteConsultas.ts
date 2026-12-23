import { QueryClient } from '@tanstack/react-query'
import { ErrorApi } from './api.ts'

const MAXIMO_REINTENTOS = 2

/** Errores que no mejoran al reintentar: los del cliente (4xx) y la falta de conexión. */
function valeLaPenaReintentar(intentos: number, error: unknown): boolean {
  if (error instanceof ErrorApi && (error.estado === 0 || (error.estado >= 400 && error.estado < 500))) {
    return false
  }
  return intentos < MAXIMO_REINTENTOS
}

export const clienteConsultas = new QueryClient({
  defaultOptions: {
    queries: { retry: valeLaPenaReintentar, refetchOnWindowFocus: true },
    mutations: { retry: false },
  },
})
