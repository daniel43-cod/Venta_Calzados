import { Outlet } from 'react-router'
import { Cargando } from '../../components/ui/Cargando.tsx'
import { SinAcceso } from '../admin/SinAcceso.tsx'
import { tieneAlguno, usePerfil } from './perfil.ts'
import type { Permiso } from './permisos.ts'

/**
 * Ruta que exige al menos uno de los permisos. Solo evita mostrar pantallas inútiles:
 * quien protege los datos es la API, que revisa el permiso en cada petición.
 */
export function RequierePermiso({ permisos }: { permisos: readonly Permiso[] }) {
  const perfil = usePerfil()
  if (!perfil) return <Cargando />
  return tieneAlguno(perfil, permisos) ? <Outlet /> : <SinAcceso />
}
