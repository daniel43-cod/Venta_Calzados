import { House, type LucideIcon } from 'lucide-react'
import type { Permiso } from '../sesion/permisos.ts'

export type OpcionMenu = {
  texto: string
  ruta: string
  icono: LucideIcon
  /** Basta con tener uno. Sin permisos, la ve cualquier usuario con sesión. */
  permisos?: readonly Permiso[]
}

export type GrupoMenu = { titulo: string; opciones: readonly OpcionMenu[] }

/**
 * Menú del panel. Solo lleva las secciones ya construidas: cada entrega agrega las suyas
 * (Punto de venta, Productos, Inventario, Compras, Reportes, Usuarios…).
 */
export const MENU: readonly GrupoMenu[] = [
  {
    titulo: 'Vender',
    opciones: [{ texto: 'Inicio', ruta: '/admin', icono: House }],
  },
]
