import { useSearchParams } from 'react-router'
import { escribirConsultaProductos, leerConsultaProductos } from './consulta.ts'
import type { ConsultaProductos } from './tipos.ts'

/** Filtros de la lista de productos en la dirección: sobreviven a una recarga y el botón Atrás funciona. */
export function useConsultaProductos() {
  const [parametros, setParametros] = useSearchParams()
  const consulta = leerConsultaProductos(parametros)

  /** Cualquier cambio de filtro vuelve a la primera página. */
  const cambiar = (cambios: Partial<ConsultaProductos>) => {
    setParametros(escribirConsultaProductos({ ...consulta, pagina: 1, ...cambios }), { replace: true })
  }

  return { consulta, cambiar }
}
