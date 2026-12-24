import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from '../../lib/api.ts'
import { TAMANO_PAGINA } from '../../lib/reglas.ts'
import { CLAVE_MI_CUENTA } from '../sesion/perfil.ts'
import type { DatosRol, DatosUsuario } from './esquemas.ts'
import type { ConsultaListado, ModuloDePermisos, Pagina, RolAsignable, RolResumen, UsuarioResumen } from './tipos.ts'

const CLAVE_USUARIOS = ['usuarios'] as const
const CLAVE_ROLES = ['roles'] as const
const CLAVE_PERMISOS = ['permisos'] as const

/** El catálogo de permisos es fijo en el código: basta con pedirlo una vez por sesión. */
const VIGENCIA_CATALOGO_MS = Number.POSITIVE_INFINITY

function parametros({ pagina, busqueda, estado }: ConsultaListado): string {
  const p = new URLSearchParams({ pagina: String(pagina), tamanoPagina: String(TAMANO_PAGINA) })
  if (busqueda.trim()) p.set('busqueda', busqueda.trim())
  if (estado !== 'todos') p.set('activo', String(estado === 'activos'))
  return p.toString()
}

// ---------- Usuarios ----------

export function useUsuarios(consulta: ConsultaListado) {
  return useQuery({
    queryKey: [...CLAVE_USUARIOS, 'lista', consulta],
    queryFn: ({ signal }) => api<Pagina<UsuarioResumen>>(`/usuarios?${parametros(consulta)}`, { senal: signal }),
    placeholderData: keepPreviousData,
  })
}

export function useRolesAsignables() {
  return useQuery({
    queryKey: [...CLAVE_USUARIOS, 'roles-asignables'],
    queryFn: ({ signal }) => api<RolAsignable[]>('/usuarios/roles-asignables', { senal: signal }),
  })
}

/** Tras cambiar usuarios cambian también los conteos de los roles y, si fue uno mismo, su perfil. */
function useRefrescarUsuarios() {
  const cliente = useQueryClient()
  return () =>
    Promise.all([
      cliente.invalidateQueries({ queryKey: CLAVE_USUARIOS }),
      cliente.invalidateQueries({ queryKey: CLAVE_ROLES }),
      cliente.invalidateQueries({ queryKey: CLAVE_MI_CUENTA }),
    ])
}

export function useCrearUsuario() {
  const refrescar = useRefrescarUsuarios()
  return useMutation({
    mutationFn: (datos: DatosUsuario & { contrasena: string }) => api<UsuarioResumen>('/usuarios', { metodo: 'POST', cuerpo: datos }),
    onSuccess: refrescar,
  })
}

export function useActualizarUsuario(id: number) {
  const refrescar = useRefrescarUsuarios()
  return useMutation({
    mutationFn: (datos: DatosUsuario) => api<UsuarioResumen>(`/usuarios/${id}`, { metodo: 'PUT', cuerpo: datos }),
    onSuccess: refrescar,
  })
}

export function useCambiarEstadoUsuario() {
  const refrescar = useRefrescarUsuarios()
  return useMutation({
    mutationFn: ({ id, activo }: { id: number; activo: boolean }) =>
      api<UsuarioResumen>(`/usuarios/${id}/estado`, { metodo: 'PUT', cuerpo: { activo } }),
    onSuccess: refrescar,
  })
}

export function useRestablecerContrasena(id: number) {
  return useMutation({
    mutationFn: (contrasenaNueva: string) => api<void>(`/usuarios/${id}/contrasena`, { metodo: 'PUT', cuerpo: { contrasenaNueva } }),
  })
}

// ---------- Roles y permisos ----------

export function useRoles(consulta: ConsultaListado) {
  return useQuery({
    queryKey: [...CLAVE_ROLES, 'lista', consulta],
    queryFn: ({ signal }) => api<Pagina<RolResumen>>(`/roles?${parametros(consulta)}`, { senal: signal }),
    placeholderData: keepPreviousData,
  })
}

export function useCatalogoPermisos() {
  return useQuery({
    queryKey: CLAVE_PERMISOS,
    queryFn: ({ signal }) => api<ModuloDePermisos[]>('/permisos', { senal: signal }),
    staleTime: VIGENCIA_CATALOGO_MS,
  })
}

/** Los roles aparecen en el selector de usuarios y sus permisos pueden cambiar el menú de quien tiene sesión. */
function useRefrescarRoles() {
  const cliente = useQueryClient()
  return () =>
    Promise.all([
      cliente.invalidateQueries({ queryKey: CLAVE_ROLES }),
      cliente.invalidateQueries({ queryKey: CLAVE_USUARIOS }),
      cliente.invalidateQueries({ queryKey: CLAVE_MI_CUENTA }),
    ])
}

function cuerpoRol({ nombre, descripcion, permisos }: DatosRol) {
  return { nombre, descripcion: descripcion || null, permisos }
}

export function useCrearRol() {
  const refrescar = useRefrescarRoles()
  return useMutation({
    mutationFn: (datos: DatosRol) => api<RolResumen>('/roles', { metodo: 'POST', cuerpo: cuerpoRol(datos) }),
    onSuccess: refrescar,
  })
}

export function useActualizarRol(id: number) {
  const refrescar = useRefrescarRoles()
  return useMutation({
    mutationFn: (datos: DatosRol) => api<RolResumen>(`/roles/${id}`, { metodo: 'PUT', cuerpo: cuerpoRol(datos) }),
    onSuccess: refrescar,
  })
}

export function useCambiarEstadoRol() {
  const refrescar = useRefrescarRoles()
  return useMutation({
    mutationFn: ({ id, activo }: { id: number; activo: boolean }) => api<RolResumen>(`/roles/${id}/estado`, { metodo: 'PUT', cuerpo: { activo } }),
    onSuccess: refrescar,
  })
}
