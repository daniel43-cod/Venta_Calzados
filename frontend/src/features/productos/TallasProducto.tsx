import { Info, LayoutGrid, Pencil, Plus, Tags, ToggleLeft, ToggleRight } from 'lucide-react'
import { useState, type ReactNode } from 'react'
import { Aviso } from '../../components/ui/Aviso.tsx'
import { Boton } from '../../components/ui/Boton.tsx'
import { BotonIcono } from '../../components/ui/BotonIcono.tsx'
import { DialogoConfirmacion } from '../../components/ui/DialogoConfirmacion.tsx'
import { Pastilla, PastillaEstado } from '../../components/ui/Pastilla.tsx'
import { Tabla } from '../../components/ui/Tabla.tsx'
import { Tarjeta } from '../../components/ui/Tarjeta.tsx'
import { mensajeDeError } from '../../lib/api.ts'
import { quetzales, rangoDePrecios } from '../../lib/dinero.ts'
import { notificar } from '../../lib/notificaciones.ts'
import { useExistenciasProducto } from '../inventario/api.ts'
import { DialogoMovimientos, type HistorialAbierto } from '../inventario/DialogoMovimientos.tsx'
import { resumenExistencias } from '../inventario/existencia.ts'
import { PastillaExistencia } from '../inventario/PastillaExistencia.tsx'
import type { ExistenciaTalla } from '../inventario/tipos.ts'
import { tieneAlguno, usePerfil } from '../sesion/perfil.ts'
import { Permisos } from '../sesion/permisos.ts'
import { useCambiarEstadoVariante } from './api.ts'
import { DialogoAgregarTallas, DialogoPrecioTallas } from './DialogosLoteTallas.tsx'
import { DialogoTalla } from './DialogoTalla.tsx'
import type { ProductoDetalle, VarianteDetalle } from './tipos.ts'
import { resumenTallas, TEXTO_ORIGEN, textoMedidas, variantesOrdenadas } from './variantes.ts'

const ENCABEZADOS_DATOS = [
  'Talla',
  'SKU',
  'Código de barras',
  'Precio',
  'Medidas',
  <abbr key="minimo" title="Existencia mínima" className="no-underline">
    Mín.
  </abbr>,
]

type Props = { producto: ProductoDetalle; puedeGestionar: boolean }

/**
 * Tallas del producto (las variantes): cada una con su SKU, código de barras, precio, existencia mínima y medidas.
 * Con inventario.ver se agrega la existencia de cada talla (tocarla abre su historial) y sus cuadros de resumen.
 */
export function TallasProducto({ producto, puedeGestionar }: Props) {
  const [editando, setEditando] = useState<VarianteDetalle | null>(null)
  const [dialogo, setDialogo] = useState<'agregar' | 'precio' | null>(null)
  const estado = useEstadoDeTalla(producto.id)
  const variantes = variantesOrdenadas(producto.variantes)
  const inventario = useInventarioDeTallas(producto.id)
  const [historial, setHistorial] = useState<HistorialAbierto | null>(null)
  const encabezados = [...ENCABEZADOS_DATOS, ...(inventario.visible ? ['Existencia'] : []), 'Estado', ...(puedeGestionar ? ['Acciones'] : [])]

  return (
    <Tarjeta
      titulo="Tallas"
      icono={LayoutGrid}
      acciones={
        puedeGestionar && (
          <div className="flex flex-wrap justify-end gap-2">
            <Boton variante="secundario" icono={<Tags aria-hidden="true" className="size-4.5" />} disabled={variantes.length === 0} onClick={() => setDialogo('precio')}>
              Mismo precio
            </Boton>
            <Boton variante="secundario" icono={<Plus aria-hidden="true" className="size-4.5" />} onClick={() => setDialogo('agregar')}>
              Agregar tallas
            </Boton>
          </div>
        )
      }
    >
      <div className="flex flex-col gap-4">
        <CuadrosResumen variantes={variantes} existencias={inventario.tallas} />
        {estado.errorDirecto && <Aviso tono="error">{estado.errorDirecto}</Aviso>}
        <div className="-mx-5">
          <Tabla etiqueta={`Tallas de ${producto.nombre}`} encabezados={encabezados}>
            {variantes.map((variante) => (
              <FilaTalla
                key={variante.id}
                variante={variante}
                existencia={
                  inventario.visible && (
                    <CeldaExistencia
                      estado={inventario.estado}
                      existencia={inventario.de(variante.id)}
                      contexto={`Talla `}
                      alAbrir={(existencia) => setHistorial({ producto: producto.nombre, existencia })}
                    />
                  )
                }
              >
                {puedeGestionar && (
                  <td className="px-2 py-1">
                    <div className="flex justify-end">
                      <BotonIcono icono={Pencil} etiqueta={`Editar talla ${variante.talla.numero}`} onClick={() => setEditando(variante)} />
                      <BotonIcono
                        icono={variante.activo ? ToggleRight : ToggleLeft}
                        etiqueta={`${variante.activo ? 'Desactivar' : 'Activar'} talla ${variante.talla.numero}`}
                        peligro={variante.activo}
                        disabled={estado.procesando}
                        requiereConexion
                        onClick={() => estado.pedir(variante)}
                      />
                    </div>
                  </td>
                )}
              </FilaTalla>
            ))}
          </Tabla>
        </div>
        {inventario.visible && (
          <p className="flex items-center gap-1.5 text-xs text-gris">
            <Info aria-hidden="true" className="size-3.5 shrink-0 text-dorado-oscuro" />
            La existencia solo cambia con compras, ventas, ajustes y devoluciones; aquí se muestra, no se edita.
          </p>
        )}
      </div>

      {inventario.visible && (
        <DialogoMovimientos
          historial={historial && { ...historial, existencia: inventario.de(historial.existencia.varianteId) ?? historial.existencia }}
          alCerrar={() => setHistorial(null)}
        />
      )}
      {puedeGestionar && (
        <>
          <DialogoTalla productoId={producto.id} variante={editando} variantes={producto.variantes} alCerrar={() => setEditando(null)} />
          <DialogoAgregarTallas producto={producto} abierto={dialogo === 'agregar'} alCerrar={() => setDialogo(null)} />
          <DialogoPrecioTallas producto={producto} abierto={dialogo === 'precio'} alCerrar={() => setDialogo(null)} />
          <DialogoConfirmacion
            abierto={estado.porDesactivar !== null}
            alCerrar={estado.cancelar}
            titulo={`Desactivar talla ${estado.porDesactivar?.talla.numero ?? ''}`}
            textoConfirmar="Desactivar"
            alConfirmar={estado.confirmar}
            procesando={estado.procesando}
            error={estado.errorDelDialogo}
          >
            <p>
              La talla deja de poder venderse y de verse en la tienda en línea. Conserva su SKU, su código y su historial; puedes
              activarla de nuevo cuando quieras.
            </p>
          </DialogoConfirmacion>
        </>
      )}
    </Tarjeta>
  )
}

/**
 * Activar va directo; desactivar pide confirmación, como con los productos. El error de activar se muestra sobre la
 * tabla; el de desactivar, en su diálogo (por ejemplo, si es la última talla activa de un producto publicado).
 */
function useEstadoDeTalla(productoId: number) {
  const cambiar = useCambiarEstadoVariante(productoId)
  const [porDesactivar, setPorDesactivar] = useState<VarianteDetalle | null>(null)
  const [errorDirecto, setErrorDirecto] = useState<string | null>(null)

  const realizar = async (variante: VarianteDetalle, activo: boolean) => {
    await cambiar.mutateAsync({ varianteId: variante.id, activo })
    notificar(`Talla ${variante.talla.numero} ${activo ? 'activada' : 'desactivada'}.`)
  }

  const pedir = (variante: VarianteDetalle) => {
    setErrorDirecto(null)
    cambiar.reset()
    if (variante.activo) {
      setPorDesactivar(variante)
      return
    }
    realizar(variante, true).catch((error: unknown) => setErrorDirecto(`Talla ${variante.talla.numero}: ${mensajeDeError(error)}`))
  }

  const confirmar = () => {
    if (!porDesactivar) return
    realizar(porDesactivar, false).then(
      () => setPorDesactivar(null),
      () => undefined, // el error queda en la mutación y se muestra en el diálogo
    )
  }

  return {
    pedir,
    confirmar,
    cancelar: () => setPorDesactivar(null),
    porDesactivar,
    errorDirecto,
    errorDelDialogo: porDesactivar && cambiar.error ? mensajeDeError(cambiar.error) : null,
    procesando: cambiar.isPending,
  }
}

type Cuadro = { titulo: string; valor: string; alerta?: boolean }

/**
 * Cuadros del boceto. Con inventario se agregan pares, tallas bajo mínimo y agotadas (en lugar de las inactivas,
 * que ya se ven en la tabla); mientras cargan se muestra "…".
 */
function CuadrosResumen({ variantes, existencias }: { variantes: VarianteDetalle[]; existencias: ExistenciasDeTallas }) {
  const resumen = resumenTallas(variantes)
  const precio: Cuadro = { titulo: 'Precio', valor: rangoDePrecios(resumen.precioMinimo, resumen.precioMaximo) ?? '—' }
  const activas: Cuadro = { titulo: 'Tallas activas', valor: String(resumen.activas) }
  const cuadros: Cuadro[] =
    existencias === 'oculto'
      ? [activas, { titulo: 'Inactivas', valor: String(resumen.inactivas) }, precio]
      : [activas, ...cuadrosDeExistencias(existencias), precio]

  return (
    <dl className={`grid grid-cols-2 gap-2.5 ${cuadros.length > 3 ? 'sm:grid-cols-[1fr_1fr_1fr_1fr_2fr]' : 'sm:grid-cols-[1fr_1fr_2fr]'}`}>
      {cuadros.map((cuadro) => (
        <div key={cuadro.titulo} className="rounded-xl border border-[#F2EDE5] bg-campo px-3 py-2.5 last:max-sm:col-span-2">
          <dt className="text-[11px] font-semibold tracking-[0.08em] text-[#7A7168] uppercase">{cuadro.titulo}</dt>
          <dd className={`font-serif text-[22px] font-semibold tabular-nums ${cuadro.alerta ? 'text-[#8A4B0F]' : ''}`}>{cuadro.valor}</dd>
        </div>
      ))}
    </dl>
  )
}

function cuadrosDeExistencias(existencias: ExistenciaTalla[] | 'cargando'): Cuadro[] {
  if (existencias === 'cargando') {
    return ['Pares', 'Bajo mínimo', 'Agotadas'].map((titulo) => ({ titulo, valor: '…' }))
  }
  const { pares, bajoMinimo, agotadas } = resumenExistencias(existencias)
  return [
    { titulo: 'Pares', valor: String(pares) },
    { titulo: 'Bajo mínimo', valor: String(bajoMinimo), alerta: bajoMinimo > 0 },
    { titulo: 'Agotadas', valor: String(agotadas) },
  ]
}

/** Lo que muestran los cuadros: oculto sin inventario.ver; las tallas ya cargadas, o "cargando" (también si falló). */
type ExistenciasDeTallas = ExistenciaTalla[] | 'cargando' | 'oculto'

/** Existencias del producto, solo para quien tiene inventario.ver. */
function useInventarioDeTallas(productoId: number) {
  const visible = tieneAlguno(usePerfil(), [Permisos.InventarioVer])
  const consulta = useExistenciasProducto(productoId, visible)
  const porVariante = new Map((consulta.data?.tallas ?? []).map((t) => [t.varianteId, t]))
  const estado: EstadoCarga = consulta.isError ? 'error' : consulta.data ? 'listo' : 'cargando'
  const tallas: ExistenciasDeTallas = !visible ? 'oculto' : consulta.data ? consulta.data.tallas : 'cargando'
  return { visible, estado, tallas, de: (varianteId: number) => porVariante.get(varianteId) }
}

type EstadoCarga = 'cargando' | 'error' | 'listo'

type PropsCelda = {
  estado: EstadoCarga
  existencia: ExistenciaTalla | undefined
  contexto: string
  alAbrir: (existencia: ExistenciaTalla) => void
}

/** Una talla inactiva sin pares no está en el inventario: se muestra "—". */
function CeldaExistencia({ estado, existencia, contexto, alAbrir }: PropsCelda) {
  if (estado === 'cargando') return <span className="text-gris">…</span>
  if (estado === 'error' || !existencia) {
    return (
      <span className="text-gris">
        <span aria-hidden="true">—</span>
        <span className="sr-only">{estado === 'error' ? 'No se pudo cargar la existencia' : 'Sin pares'}</span>
      </span>
    )
  }
  return <PastillaExistencia existencia={existencia} contexto={contexto} alAbrirHistorial={() => alAbrir(existencia)} />
}

/** Una talla; existencia es su celda (solo con inventario.ver) y children son las acciones (solo para quien gestiona). */
function FilaTalla({ variante, existencia, children }: { variante: VarianteDetalle; existencia?: ReactNode; children?: ReactNode }) {
  const medidas = textoMedidas(variante.medidas)
  const sinDato = (texto: string) => (
    <span className="text-gris">
      <span aria-hidden="true">—</span>
      <span className="sr-only">{texto}</span>
    </span>
  )

  return (
    <tr className={variante.activo ? undefined : 'text-gris'}>
      <td className="px-4 py-2.5">
        <span className="inline-flex h-7 min-w-8 items-center justify-center rounded-lg bg-[#F3EDE4] px-1.5 font-bold text-tinta tabular-nums">
          {variante.talla.numero}
        </span>
      </td>
      <td className="px-4 py-2.5 font-mono text-[13px] tracking-wide whitespace-nowrap">{variante.sku}</td>
      <td className="px-4 py-2.5">
        {variante.codigoBarras ? (
          <div className="flex flex-col items-start gap-1">
            <span className="font-mono text-[13px] tracking-wide">{variante.codigoBarras}</span>
            {variante.origenCodigoBarras && (
              <Pastilla tono={variante.origenCodigoBarras === 'generado' ? 'dorado' : 'neutro'}>
                {TEXTO_ORIGEN[variante.origenCodigoBarras]}
              </Pastilla>
            )}
          </div>
        ) : (
          <span className="text-gris">Sin código</span>
        )}
      </td>
      <td className="px-4 py-2.5 whitespace-nowrap tabular-nums">{quetzales(variante.precio)}</td>
      <td className="max-w-56 px-4 py-2.5">
        {medidas ?? sinDato('Sin medidas')}
        {variante.medidas.descripcion && <div className="text-xs text-gris">{variante.medidas.descripcion}</div>}
      </td>
      <td className="px-4 py-2.5 tabular-nums">{variante.existenciaMinima}</td>
      {existencia && <td className="px-4 py-2.5 whitespace-nowrap">{existencia}</td>}
      <td className="px-4 py-2.5 text-right">
        <PastillaEstado activo={variante.activo} femenino />
      </td>
      {children}
    </tr>
  )
}
