import { describe, expect, it } from 'vitest'
import { Permisos } from '../sesion/permisos.ts'
import type { PerfilUsuario } from '../sesion/tipos.ts'
import { motivoDeBloqueo } from './MatrizPermisos.tsx'

function actor(tipo: PerfilUsuario['rol']['tipo'], permisos: string[]): PerfilUsuario {
  return { id: 1, nombre: 'A', apellido: 'B', telefono: '41112222', nombreUsuario: 'ab', rol: { id: 1, nombre: 'X', tipo }, permisos }
}

const superadmin = actor('superadmin', ['usuarios.gestionar', 'roles.gestionar', 'ventas.ver', 'reportes.ver'])
const adminSinReportes = actor('admin', ['usuarios.gestionar', 'roles.gestionar', 'ventas.ver'])

describe('motivoDeBloqueo (mismas reglas que Rol.AsignarPermisos)', () => {
  it.each([Permisos.UsuariosGestionar, Permisos.RolesGestionar])('un rol normal no recibe %s, ni de manos del superadmin', (permiso) => {
    expect(motivoDeBloqueo(permiso, 'normal', superadmin)).toBe('Solo el rol Administrador puede tenerlo.')
  })

  it('el superadmin sí puede dar los permisos de administración al rol Administrador', () => {
    expect(motivoDeBloqueo(Permisos.UsuariosGestionar, 'admin', superadmin)).toBeNull()
  })

  it('nadie da ni quita un permiso que no tiene', () => {
    expect(motivoDeBloqueo('reportes.ver', 'normal', adminSinReportes)).toBe('No puedes dar ni quitar un permiso que tú no tienes.')
  })

  it('un permiso común que el actor tiene queda libre', () => {
    expect(motivoDeBloqueo('ventas.ver', 'normal', adminSinReportes)).toBeNull()
  })
})
