import type { ReactNode } from 'react'
import { NavLink, Navigate, Outlet } from 'react-router'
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
      {visibles.length > 1 && (
        <nav aria-label="Pestañas de la sección" className="mb-5 flex gap-1 border-b border-borde">
          {visibles.map((pestana) => (
            <NavLink
              key={pestana.ruta}
              to={pestana.ruta}
              end
              className={({ isActive }) =>
                `-mb-px flex min-h-11 items-center border-b-2 px-4 text-[15px] font-semibold no-underline ${
                  isActive ? 'border-dorado text-tinta' : 'border-transparent text-gris hover:text-tinta'
                }`
              }
            >
              {pestana.texto}
            </NavLink>
          ))}
        </nav>
      )}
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
