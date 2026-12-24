import type { Permiso } from './permisos.ts'

export type TipoRol = 'normal' | 'admin' | 'superadmin'

export type RolDeUsuario = { id: number; nombre: string; tipo: TipoRol }

/** Datos del usuario con sesión y sus permisos efectivos (GET /api/mi-cuenta). */
export type PerfilUsuario = {
  id: number
  nombre: string
  apellido: string
  telefono: string
  nombreUsuario: string
  rol: RolDeUsuario
  permisos: (Permiso | string)[]
}

export type RespuestaSesion = { tokenAcceso: string; expiraEn: string; perfil: PerfilUsuario }
