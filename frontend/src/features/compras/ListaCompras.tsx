import { Plus } from 'lucide-react'
import { useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import { Aviso } from '../../components/ui/Aviso.tsx'
import { Boton } from '../../components/ui/Boton.tsx'
import { Buscador } from '../../components/ui/Buscador.tsx'
import { Cargando } from '../../components/ui/Cargando.tsx'
import { Paginacion } from '../../components/ui/Paginacion.tsx'
import { Segmentado } from '../../components/ui/Segmentado.tsx'
import { ListadoVacio, Tabla, TarjetaListado } from '../../components/ui/Tabla.tsx'
import { mensajeDeError } from '../../lib/api.ts'
import { quetzales } from '../../lib/dinero.ts'
import { fechaCorta } from '../../lib/fechas.ts'
import { useBusquedaRetardada } from '../../lib/useBusquedaRetardada.ts'
import { textoPares } from '../inventario/existencia.ts'
import { useCompras } from './apiCompras.ts'
import { escribirConsultaCompras, leerConsultaCompras, OPCIONES_FILTRO_COMPRA } from './consultaCompras.ts'
import { FormularioCompra } from './FormularioCompra.tsx'
import { PastillaCompra } from './PastillaCompra.tsx'
import { rutaDetalleCompra } from './rutasCompras.ts'
import type { CompraResumen, ConsultaCompras } from './tipos.ts'

const ENCABEZADOS = ['Compra', 'Fecha', 'Proveedor', 'Pares', 'Total', 'Estado'] as const

/** Compras, de la más reciente a la más antigua; las anuladas solo con su filtro. Se abre una para armarla, confirmarla o anularla. */
export function ListaCompras() {
  const { consulta, cambiar } = useConsultaCompras()
  const [texto, setTexto] = useBusquedaRetardada(consulta.busqueda, (busqueda) => cambiar({ busqueda }))
  const compras = useCompras(consulta)
  const [creando, setCreando] = useState(false)
  const conFiltros = consulta.busqueda !== '' || consulta.filtro !== 'vigentes'

  return (
    <div className="flex flex-col gap-4">
      <div className="flex flex-wrap items-center gap-3">
        <Buscador valor={texto} alCambiar={setTexto} etiqueta="Buscar compras" placeholder="Buscar por número, proveedor o documento" />
        <Segmentado etiqueta="Estado" opciones={OPCIONES_FILTRO_COMPRA} valor={consulta.filtro} alCambiar={(filtro) => cambiar({ filtro })} />
        <Boton icono={<Plus aria-hidden="true" className="size-4.5" />} requiereConexion onClick={() => setCreando(true)} className="ml-auto">
          Nueva compra
        </Boton>
      </div>

      <TarjetaListado>
        {compras.isPending ? (
          <Cargando texto="Cargando compras…" />
        ) : compras.isError ? (
          <div className="p-4">
            <Aviso tono="error">No se pudieron cargar las compras. {mensajeDeError(compras.error)}</Aviso>
          </div>
        ) : compras.data.elementos.length === 0 ? (
          <ListadoVacio>
            {consulta.filtro === 'vigentes' && consulta.busqueda !== ''
              ? 'Ninguna compra vigente coincide. Si la buscas anulada, usa el filtro Anuladas.'
              : conFiltros
                ? 'Ninguna compra coincide con los filtros.'
                : 'Todavía no hay compras. Lo que ya está en la tienda entra como la primera compra.'}
          </ListadoVacio>
        ) : (
          <>
            <Tabla etiqueta="Compras" encabezados={ENCABEZADOS}>
              {compras.data.elementos.map((compra) => (
                <FilaCompra key={compra.id} compra={compra} />
              ))}
            </Tabla>
            <Paginacion
              pagina={compras.data.numeroPagina}
              totalPaginas={compras.data.totalPaginas}
              total={compras.data.total}
              nombres={{ uno: 'compra', varios: 'compras' }}
              alCambiar={(pagina) => cambiar({ pagina })}
            />
          </>
        )}
      </TarjetaListado>
      <FormularioCompra abierto={creando} alCerrar={() => setCreando(false)} />
    </div>
  )
}

/** Consulta en la dirección: sobrevive a una recarga y el botón Atrás funciona. Cambiar un filtro vuelve a la página 1. */
function useConsultaCompras() {
  const [parametros, setParametros] = useSearchParams()
  const consulta = leerConsultaCompras(parametros)
  const cambiar = (cambios: Partial<ConsultaCompras>) =>
    setParametros(escribirConsultaCompras({ ...consulta, pagina: 1, ...cambios }), { replace: true })
  return { consulta, cambiar }
}

function FilaCompra({ compra }: { compra: CompraResumen }) {
  return (
    <tr>
      <td className="px-4 py-3">
        <Link
          to={rutaDetalleCompra(compra.id)}
          className="font-mono font-semibold tracking-wide text-tinta underline-offset-4 hover:text-cafe hover:underline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-dorado"
        >
          {compra.numero}
        </Link>
        {compra.numeroDocumento && <div className="text-[13px] text-gris">Doc. {compra.numeroDocumento}</div>}
      </td>
      <td className="px-4 py-3 whitespace-nowrap">{fechaCorta(compra.fecha)}</td>
      <td className="px-4 py-3">{compra.proveedor.nombre}</td>
      <td className="px-4 py-3 whitespace-nowrap tabular-nums">{textoPares(compra.pares)}</td>
      <td className="px-4 py-3 font-semibold whitespace-nowrap tabular-nums">{quetzales(compra.total)}</td>
      <td className="px-4 py-3 text-right">
        <PastillaCompra estado={compra.estado} />
      </td>
    </tr>
  )
}
