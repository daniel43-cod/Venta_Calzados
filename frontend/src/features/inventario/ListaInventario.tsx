import { TriangleAlert } from 'lucide-react'
import { useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import { Aviso } from '../../components/ui/Aviso.tsx'
import { Buscador } from '../../components/ui/Buscador.tsx'
import { Cargando } from '../../components/ui/Cargando.tsx'
import { Paginacion } from '../../components/ui/Paginacion.tsx'
import { Pastilla } from '../../components/ui/Pastilla.tsx'
import { Segmentado } from '../../components/ui/Segmentado.tsx'
import { ListadoVacio, Tabla, TarjetaListado } from '../../components/ui/Tabla.tsx'
import { mensajeDeError } from '../../lib/api.ts'
import { useBusquedaRetardada } from '../../lib/useBusquedaRetardada.ts'
import { EncabezadoPagina } from '../admin/EncabezadoPagina.tsx'
import { rutaDetalleProducto } from '../catalogo/SeccionCatalogo.tsx'
import { MiniaturaProducto } from '../productos/MiniaturaProducto.tsx'
import { tieneAlguno, usePerfil } from '../sesion/perfil.ts'
import { Permisos } from '../sesion/permisos.ts'
import { useInventario } from './api.ts'
import { escribirConsultaInventario, leerConsultaInventario, OPCIONES_FILTRO } from './consulta.ts'
import { DialogoMovimientos, type HistorialAbierto } from './DialogoMovimientos.tsx'
import { textoExistencia, textoPares } from './existencia.ts'
import type { ConsultaInventario, EstadoExistencia, ExistenciasProducto, ExistenciaTalla } from './tipos.ts'

const ENCABEZADOS = ['Producto', 'Tallas', 'Pares'] as const

/** Colores de las fichas: los mismos de las pastillas (verde, ámbar, rojo). */
const CLASES_FICHA: Record<EstadoExistencia, string> = {
  disponible: 'bg-green-50 text-green-800 border-green-200',
  bajoMinimo: 'bg-[#FDF1DC] text-[#8A4B0F] border-[#F1D9AE]',
  agotado: 'bg-[#FBE9E7] text-[#9A3412] border-[#F3C9C2]',
}

/**
 * Inventario: una fila por producto, con cada talla como ficha de color con sus pares. Tocar una ficha abre su
 * historial. Solo se mira: la existencia cambia con compras, ajustes y ventas.
 */
export function ListaInventario() {
  const { consulta, cambiar } = useConsultaInventario()
  const [texto, setTexto] = useBusquedaRetardada(consulta.busqueda, (busqueda) => cambiar({ busqueda }))
  const inventario = useInventario(consulta)
  const perfil = usePerfil()
  const enlazarProductos = tieneAlguno(perfil, [Permisos.ProductosVer, Permisos.ProductosGestionar])
  const puedeAjustar = tieneAlguno(perfil, [Permisos.InventarioAjustar])
  const [historial, setHistorial] = useState<HistorialAbierto | null>(null)
  const conFiltros = consulta.busqueda !== '' || consulta.filtro !== 'todos'

  return (
    <>
      <EncabezadoPagina titulo="Inventario" />
      <div className="flex flex-col gap-4">
        <div className="flex flex-wrap items-center gap-3">
          <Buscador valor={texto} alCambiar={setTexto} etiqueta="Buscar en el inventario" placeholder="Buscar por nombre, código, SKU o código de barras" />
          <Segmentado etiqueta="Existencia" opciones={OPCIONES_FILTRO} valor={consulta.filtro} alCambiar={(filtro) => cambiar({ filtro })} />
        </div>
        <Leyenda puedeAjustar={puedeAjustar} />

        <TarjetaListado>
          {inventario.isPending ? (
            <Cargando texto="Cargando inventario…" />
          ) : inventario.isError ? (
            <div className="p-4">
              <Aviso tono="error">No se pudo cargar el inventario. {mensajeDeError(inventario.error)}</Aviso>
            </div>
          ) : inventario.data.elementos.length === 0 ? (
            <ListadoVacio>{conFiltros ? 'Ningún producto coincide con los filtros.' : 'Todavía no hay productos en el inventario.'}</ListadoVacio>
          ) : (
            <>
              <Tabla etiqueta="Existencias por producto" encabezados={ENCABEZADOS}>
                {inventario.data.elementos.map((producto) => (
                  <FilaProducto
                    key={producto.productoId}
                    producto={producto}
                    enlazar={enlazarProductos}
                    alAbrirHistorial={(existencia) => setHistorial({ producto: producto.nombre, existencia })}
                  />
                ))}
              </Tabla>
              <Paginacion
                pagina={inventario.data.numeroPagina}
                totalPaginas={inventario.data.totalPaginas}
                total={inventario.data.total}
                nombres={{ uno: 'producto', varios: 'productos' }}
                alCambiar={(pagina) => cambiar({ pagina })}
              />
            </>
          )}
        </TarjetaListado>
      </div>
      <DialogoMovimientos historial={conExistenciaActual(historial, inventario.data?.elementos)} alCerrar={() => setHistorial(null)} />
    </>
  )
}

/** Tras un ajuste la lista se vuelve a pedir: el diálogo muestra la talla actualizada (si sigue en la página). */
function conExistenciaActual(historial: HistorialAbierto | null, productos: ExistenciasProducto[] = []): HistorialAbierto | null {
  if (!historial) return null
  const actual = productos.flatMap((p) => p.tallas).find((t) => t.varianteId === historial.existencia.varianteId)
  return actual ? { ...historial, existencia: actual } : historial
}

/** Consulta en la dirección: sobrevive a una recarga y el botón Atrás funciona. Cambiar un filtro vuelve a la página 1. */
function useConsultaInventario() {
  const [parametros, setParametros] = useSearchParams()
  const consulta = leerConsultaInventario(parametros)
  const cambiar = (cambios: Partial<ConsultaInventario>) =>
    setParametros(escribirConsultaInventario({ ...consulta, pagina: 1, ...cambios }), { replace: true })
  return { consulta, cambiar }
}

/** Qué significa cada color; el estado también se nombra en cada ficha (no depende solo del color). */
function Leyenda({ puedeAjustar }: { puedeAjustar: boolean }) {
  return (
    <p className="flex flex-wrap items-center gap-2 text-[13px] text-gris">
      <span>Cada ficha es una talla con sus pares:</span>
      <Pastilla tono="exito">Con pares</Pastilla>
      <Pastilla tono="alerta">Bajo mínimo</Pastilla>
      <Pastilla tono="peligro">Agotado</Pastilla>
      <span>{puedeAjustar ? 'Tócala para ver su historial o ajustarla.' : 'Tócala para ver su historial.'}</span>
    </p>
  )
}

type PropsFila = { producto: ExistenciasProducto; enlazar: boolean; alAbrirHistorial: (existencia: ExistenciaTalla) => void }

function FilaProducto({ producto, enlazar, alAbrirHistorial }: PropsFila) {
  return (
    <tr>
      <td className="px-4 py-2.5">
        <div className="flex items-center gap-3">
          <MiniaturaProducto url={producto.urlMiniatura} />
          <div className="min-w-0">
            {enlazar ? (
              <Link
                to={rutaDetalleProducto(producto.productoId)}
                className="font-semibold text-tinta underline-offset-4 hover:text-cafe hover:underline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-dorado"
              >
                {producto.nombre}
              </Link>
            ) : (
              <span className="font-semibold">{producto.nombre}</span>
            )}
            <div className="text-[13px] text-gris">
              {producto.marca} · <span className="font-mono tracking-wide">{producto.codigo}</span>
            </div>
            {!producto.activo && (
              <div className="mt-1">
                <Pastilla tono="neutro">Inactivo</Pastilla>
              </div>
            )}
          </div>
        </div>
      </td>
      <td className="px-4 py-2.5">
        {producto.tallas.length === 0 ? (
          <span className="text-gris">Sin tallas activas</span>
        ) : (
          <ul className="flex flex-wrap gap-1.5" aria-label={`Tallas de ${producto.nombre}`}>
            {producto.tallas.map((existencia) => (
              <li key={existencia.varianteId}>
                <FichaTalla existencia={existencia} producto={producto.nombre} alAbrir={() => alAbrirHistorial(existencia)} />
              </li>
            ))}
          </ul>
        )}
      </td>
      <td className="px-4 py-2.5 text-right font-semibold whitespace-nowrap tabular-nums">{textoPares(producto.totalPares)}</td>
    </tr>
  )
}

type PropsFicha = { existencia: ExistenciaTalla; producto: string; alAbrir: () => void }

/** Talla arriba y pares abajo; bajo mínimo lleva además un ícono de alerta. Las inactivas con pares van con borde punteado. */
function FichaTalla({ existencia, producto, alAbrir }: PropsFicha) {
  const inactiva = existencia.activa ? '' : ' (talla inactiva)'
  return (
    <button
      type="button"
      onClick={alAbrir}
      aria-label={`${producto} talla ${existencia.talla}${inactiva}: ${textoExistencia(existencia)}. Ver historial`}
      className={`flex min-h-11 min-w-12 cursor-pointer flex-col items-center justify-center rounded-lg border px-2 py-0.5 leading-tight focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-dorado ${
        CLASES_FICHA[existencia.estado]
      } ${existencia.activa ? '' : 'border-dashed opacity-75'}`}
    >
      <span aria-hidden="true" className="text-[15px] font-bold text-tinta tabular-nums">
        {existencia.talla}
      </span>
      <span aria-hidden="true" className="flex items-center gap-0.5 text-xs font-semibold tabular-nums">
        {existencia.estado === 'bajoMinimo' && <TriangleAlert className="size-3" />}
        {existencia.cantidad}
      </span>
    </button>
  )
}
