import { useQuery } from '@tanstack/react-query'
import { api } from '../../lib/api.ts'
import type { Permiso } from './permisos.ts'
import type { PerfilUsuario } from './tipos.ts'

export const CLAVE_MI_CUENTA = ['mi-cuenta'] as const

/** Un minuto: si cambian los permisos del rol, el menú se actualiza pronto sin consultar en cada pantalla. */
const VIGENCIA_PERFIL_MS = 60_000

/**
 * Perfil del usuario con sesión. Llega con el inicio de sesión y se vuelve a pedir al regresar a la ventana,
 * para que el menú refleje cambios de rol o de permisos.
 */
export function usePerfil(): PerfilUsuario | undefined {
  return useQuery({
    queryKey: CLAVE_MI_CUENTA,
    queryFn: ({ signal }) => api<PerfilUsuario>('/mi-cuenta', { senal: signal }),
    staleTime: VIGENCIA_PERFIL_MS,
  }).data
}

/** Si el perfil tiene al menos uno de los permisos indicados. */
export function tieneAlguno(perfil: PerfilUsuario | undefined, permisos: readonly Permiso[]): boolean {
  return perfil !== undefined && permisos.some((permiso) => perfil.permisos.includes(permiso))
}
