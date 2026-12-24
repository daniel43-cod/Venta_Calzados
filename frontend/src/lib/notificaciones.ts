import { create } from 'zustand'

const DURACION_MS = 4500

export type Notificacion = { id: number; texto: string }

type AlmacenNotificaciones = {
  notificaciones: Notificacion[]
  quitar: (id: number) => void
}

let siguienteId = 1

export const useNotificaciones = create<AlmacenNotificaciones>()((set) => ({
  notificaciones: [],
  quitar: (id) => set((s) => ({ notificaciones: s.notificaciones.filter((n) => n.id !== id) })),
}))

/** Muestra un aviso breve de que algo salió bien ("Usuario creado."). Desaparece solo. */
export function notificar(texto: string): void {
  const id = siguienteId++
  useNotificaciones.setState((s) => ({ notificaciones: [...s.notificaciones, { id, texto }] }))
  setTimeout(() => useNotificaciones.getState().quitar(id), DURACION_MS)
}
