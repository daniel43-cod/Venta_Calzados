import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from '../../lib/api.ts'
import { parametrosListado, type ConsultaListado, type FiltroEstado, type Pagina } from '../../lib/listados.ts'
import { TAMANO_PAGINA, TAMANO_PAGINA_MAXIMO } from '../../lib/reglas.ts'
import type { DatosNombre, DatosTalla } from './esquemas.ts'
import type { ConEstado, ElementoCatalogo, TallaResumen } from './tipos.ts'

const CLAVE_CATALOGO = 'catalogo'

/** Las listas simples (marcas, categorías, tallas y proveedores) tienen los mismos endpoints: listar, crear, editar y activar o desactivar. */
export type ApiCatalogo<T extends ConEstado, D> = {
  useLista: (consulta: ConsultaListado) => ReturnType<typeof useQuery<Pagina<T>>>
  /** Todos los elementos para elegir en una lista desplegable (hasta el máximo por página que acepta la API). */
  useParaElegir: (estado: FiltroEstado) => ReturnType<typeof useQuery<T[]>>
  useCrear: () => ReturnType<typeof useMutation<T, Error, D>>
  useActualizar: (id: number) => ReturnType<typeof useMutation<T, Error, D>>
  useCambiarEstado: () => ReturnType<typeof useMutation<T, Error, { id: number; activo: boolean }>>
}

/** Lo que necesita un listado: leer y activar o desactivar (no depende de los datos del formulario). */
export type ApiListado<T extends ConEstado> = Pick<ApiCatalogo<T, never>, 'useLista' | 'useCambiarEstado'>

export function crearApiCatalogo<T extends ConEstado, D>(
  recurso: string,
  tamanoPagina = TAMANO_PAGINA,
): ApiCatalogo<T, D> {
  const clave = [CLAVE_CATALOGO, recurso] as const

  function useRefrescar() {
    const cliente = useQueryClient()
    return () => cliente.invalidateQueries({ queryKey: clave })
  }

  return {
    useLista: (consulta) =>
      useQuery({
        queryKey: [...clave, 'lista', consulta],
        queryFn: ({ signal }) => api<Pagina<T>>(`/${recurso}?${parametrosListado(consulta, tamanoPagina)}`, { senal: signal }),
        placeholderData: keepPreviousData,
      }),
    useParaElegir: (estado) =>
      useQuery({
        queryKey: [...clave, 'para-elegir', estado],
        queryFn: async ({ signal }) => {
          const consulta = { pagina: 1, busqueda: '', estado }
          const pagina = await api<Pagina<T>>(`/${recurso}?${parametrosListado(consulta, TAMANO_PAGINA_MAXIMO)}`, { senal: signal })
          return pagina.elementos
        },
      }),
    useCrear: () => {
      const refrescar = useRefrescar()
      return useMutation({ mutationFn: (datos: D) => api<T>(`/${recurso}`, { metodo: 'POST', cuerpo: datos }), onSuccess: refrescar })
    },
    useActualizar: (id) => {
      const refrescar = useRefrescar()
      return useMutation({ mutationFn: (datos: D) => api<T>(`/${recurso}/${id}`, { metodo: 'PUT', cuerpo: datos }), onSuccess: refrescar })
    },
    useCambiarEstado: () => {
      const refrescar = useRefrescar()
      return useMutation({
        mutationFn: ({ id, activo }: { id: number; activo: boolean }) => api<T>(`/${recurso}/${id}/estado`, { metodo: 'PUT', cuerpo: { activo } }),
        onSuccess: refrescar,
      })
    },
  }
}

export const apiMarcas = crearApiCatalogo<ElementoCatalogo, DatosNombre>('marcas')
export const apiCategorias = crearApiCatalogo<ElementoCatalogo, DatosNombre>('categorias')
export const apiTallas = crearApiCatalogo<TallaResumen, DatosTalla>('tallas', TAMANO_PAGINA_MAXIMO)
