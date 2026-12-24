import type { RolDeUsuario, TipoRol } from '../sesion/tipos.ts'

/** Una página de un listado (Application/Comun/Paginacion.cs). */
export type Pagina<T> = {
  elementos: T[]
  numeroPagina: number
  tamanoPagina: number
  total: number
  totalPaginas: number
}

/** Filtro de estado de los listados; "todos" no envía el filtro. */
export type FiltroEstado = 'activos' | 'inactivos' | 'todos'

export type ConsultaListado = { pagina: number; busqueda: string; estado: FiltroEstado }

export type UsuarioResumen = {
  id: number
  nombre: string
  apellido: string
  telefono: string
  nombreUsuario: string
  rol: RolDeUsuario
  activo: boolean
  /** Falso en la fila de uno mismo: solo puede editar sus datos. */
  puedeGestionar: boolean
}

export type RolAsignable = { id: number; nombre: string }

export type RolResumen = {
  id: number
  nombre: string
  descripcion: string | null
  tipo: TipoRol
  activo: boolean
  usuariosActivos: number
  permisos: string[]
}

export type PermisoDelCatalogo = { codigo: string; descripcion: string }

export type ModuloDePermisos = { modulo: string; permisos: PermisoDelCatalogo[] }
