import { House, Package, Truck, UsersRound, type LucideIcon } from 'lucide-react'
import { Zapato } from '../../components/iconos.ts'
import { Permisos, type Permiso } from '../sesion/permisos.ts'

export const RUTA_INICIO_PANEL = '/admin'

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
    opciones: [{ texto: 'Inicio', ruta: RUTA_INICIO_PANEL, icono: House }],
  },
  {
    titulo: 'Catálogo',
    opciones: [
      { texto: 'Productos', ruta: '/admin/productos', icono: Zapato, permisos: [Permisos.ProductosVer, Permisos.ProductosGestionar] },
      { texto: 'Inventario', ruta: '/admin/inventario', icono: Package, permisos: [Permisos.InventarioVer] },
      { texto: 'Compras', ruta: '/admin/compras', icono: Truck, permisos: [Permisos.ComprasGestionar] },
    ],
  },
  {
    titulo: 'Administración',
    opciones: [{ texto: 'Usuarios', ruta: '/admin/usuarios', icono: UsersRound, permisos: [Permisos.UsuariosGestionar, Permisos.RolesGestionar] }],
  },
]
