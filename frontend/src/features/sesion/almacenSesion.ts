import { create } from 'zustand'

export type EstadoSesion = 'verificando' | 'anonima' | 'iniciada'

type AlmacenSesion = {
  estado: EstadoSesion
  /** Token de acceso. Vive solo en memoria (nunca en localStorage); al recargar se renueva con la cookie. */
  token: string | null
  iniciar: (token: string) => void
  terminar: () => void
}

export const useAlmacenSesion = create<AlmacenSesion>()((set) => ({
  estado: 'verificando',
  token: null,
  iniciar: (token) => set({ estado: 'iniciada', token }),
  terminar: () => set({ estado: 'anonima', token: null }),
}))
