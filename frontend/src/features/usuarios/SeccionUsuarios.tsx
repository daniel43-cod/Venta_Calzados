import type { ReactNode } from 'react'
import { Navigate, Outlet } from 'react-router'
import { Pestanas } from '../../components/ui/Pestanas.tsx'
import { EncabezadoPagina } from '../admin/EncabezadoPagina.tsx'
import { tieneAlguno, usePerfil } from '../sesion/perfil.ts'
import { Permisos } from '../sesion/permisos.ts'

export const RUTA_USUARIOS = '/admin/usuarios'
export const RUTA_ROLES = '/admin/usuarios/roles'

const PESTANAS = [
  { texto: 'Usuarios', ruta: RUTA_USUARIOS, permiso: Permisos.UsuariosGestionar },
  { texto: 'Roles', ruta: RUTA_ROLES, permiso: Permisos.RolesGestionar },
] as const

/** Sección Usuarios con sus pestañas. Cada pestaña aparece solo con su permiso. */
export function SeccionUsuarios() {
  const perfil = usePerfil()
  const visibles = PESTANAS.filter((p) => tieneAlguno(perfil, [p.permiso]))

  return (
    <>
      <EncabezadoPagina titulo="Usuarios" />
      {visibles.length > 1 && <Pestanas pestanas={visibles} />}
      <Outlet />
    </>
  )
}

/** Entrar a /admin/usuarios sin permiso de usuarios pero con el de roles lleva directo a Roles. */
export function InicioSeccionUsuarios({ children }: { children: ReactNode }) {
  const perfil = usePerfil()
  if (!tieneAlguno(perfil, [Permisos.UsuariosGestionar]) && tieneAlguno(perfil, [Permisos.RolesGestionar])) {
    return <Navigate to={RUTA_ROLES} replace />
  }
  return children
}
