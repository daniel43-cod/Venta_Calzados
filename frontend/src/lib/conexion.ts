import { useSyncExternalStore } from 'react'

function suscribir(avisar: () => void): () => void {
  window.addEventListener('online', avisar)
  window.addEventListener('offline', avisar)
  return () => {
    window.removeEventListener('online', avisar)
    window.removeEventListener('offline', avisar)
  }
}

/** Indica si el navegador tiene conexión. Sin conexión el panel es de solo lectura. */
export function useEnLinea(): boolean {
  return useSyncExternalStore(suscribir, () => navigator.onLine)
}
