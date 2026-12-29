import type { RolDeUsuario, TipoRol } from '../sesion/tipos.ts'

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
