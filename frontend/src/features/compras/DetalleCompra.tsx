import { ArrowLeft, Ban, CircleCheck, ListChecks, Pencil, Plus, Trash2, TriangleAlert } from 'lucide-react'
import { useState } from 'react'
import { Link, useParams } from 'react-router'
import { Aviso } from '../../components/ui/Aviso.tsx'
import { Boton } from '../../components/ui/Boton.tsx'
import { BotonIcono } from '../../components/ui/BotonIcono.tsx'
import { Cargando } from '../../components/ui/Cargando.tsx'
import { DialogoConfirmacion } from '../../components/ui/DialogoConfirmacion.tsx'
import { Tarjeta } from '../../components/ui/Tarjeta.tsx'
import { ErrorApi, mensajeDeError } from '../../lib/api.ts'
import { quetzales } from '../../lib/dinero.ts'
import { fechaCorta, fechaHora } from '../../lib/fechas.ts'
import { notificar } from '../../lib/notificaciones.ts'
import { NoEncontrada } from '../admin/NoEncontrada.tsx'
import { textoPares } from '../inventario/existencia.ts'
import { MiniaturaProducto } from '../productos/MiniaturaProducto.tsx'
import { tieneAlguno, usePerfil } from '../sesion/perfil.ts'
import { Permisos } from '../sesion/permisos.ts'
import { useCambiarEstadoCompra, useCompra, useFijarTallasCompra } from './apiCompras.ts'
import { DialogoTallasCompra } from './DialogoTallasCompra.tsx'
import { costoSuperaPrecio } from './esquemasCompra.ts'
import { FormularioCompra } from './FormularioCompra.tsx'
import { agruparPorProducto, type GrupoProducto } from './lineasCompra.ts'
import { PastillaCompra } from './PastillaCompra.tsx'
import { idDeCompra, RUTA_COMPRAS } from './rutasCompras.ts'
import type { CompraCompleta, LineaCompra } from './tipos.ts'

const ENCABEZADOS_TALLAS = ['Talla', 'Pares', 'Costo por par', 'Subtotal'] as const

/** Detalle de una compra: en borrador se arma (encabezado y tallas), se confirma o se anula; confirmada o anulada solo se consulta. */
export function DetalleCompra() {
  const id = idDeCompra(useParams().id)
  return id === null ? <NoEncontrada /> : <CargaDeLaCompra key={id} id={id} />
}

function CargaDeLaCompra({ id }: { id: number }) {
  const compra = useCompra(id)

  if (compra.data) return <Detalle compra={compra.data} />
  if (compra.error instanceof ErrorApi && compra.error.estado === 404) return <NoEncontrada />
  return compra.isError ? (
    <Aviso tono="error">No se pudo cargar la compra. {mensajeDeError(compra.error)}</Aviso>
  ) : (
    <Cargando texto="Cargando compra…" />
  )
}

type Dialogos =
  | { tipo: 'encabezado' }
  | { tipo: 'tallas'; producto?: { productoId: number; codigo: string } }
  | { tipo: 'confirmar' }
  | { tipo: 'anular' }
  | null

function Detalle({ compra }: { compra: CompraCompleta }) {
  const [dialogo, setDialogo] = useState<Dialogos>(null)
  const perfil = usePerfil()
  const borrador = compra.estado === 'borrador'
  const puedeAnular = borrador || (compra.estado === 'confirmada' && tieneAlguno(perfil, [Permisos.ComprasAnular]))
  const cerrar = () => setDialogo(null)

  return (
    <>
      <Encabezado compra={compra} />
      <div className="mb-5 flex flex-wrap items-center gap-2.5">
        {borrador && (
          <>
            <Boton variante="fantasma" icono={<Pencil aria-hidden="true" className="size-4.5" />} requiereConexion onClick={() => setDialogo({ tipo: 'encabezado' })}>
              Editar datos
            </Boton>
            <Boton variante="secundario" icono={<Plus aria-hidden="true" className="size-4.5" />} requiereConexion onClick={() => setDialogo({ tipo: 'tallas' })}>
              Agregar tallas
            </Boton>
          </>
        )}
        {puedeAnular && (
          <Boton variante="fantasma" icono={<Ban aria-hidden="true" className="size-4.5" />} requiereConexion onClick={() => setDialogo({ tipo: 'anular' })}>
            {borrador ? 'Anular borrador' : 'Anular compra'}
          </Boton>
        )}
        {borrador && (
          <Boton
            icono={<CircleCheck aria-hidden="true" className="size-4.5" />}
            requiereConexion
            disabled={compra.tallas.length === 0}
            title={compra.tallas.length === 0 ? 'Agrega al menos una talla para confirmar.' : undefined}
            onClick={() => setDialogo({ tipo: 'confirmar' })}
            className="sm:ml-auto"
          >
            Confirmar compra
          </Boton>
        )}
      </div>
      <EstadoDeLaCompra compra={compra} />
      <TallasDeLaCompra compra={compra} alCorregir={(grupo) => setDialogo({ tipo: 'tallas', producto: grupo })} />

      <FormularioCompra abierto={dialogo?.tipo === 'encabezado'} alCerrar={cerrar} compra={compra} />
      <DialogoTallasCompra
        abierto={dialogo?.tipo === 'tallas'}
        alCerrar={cerrar}
        compra={compra}
        producto={dialogo?.tipo === 'tallas' ? dialogo.producto : undefined}
      />
      <ConfirmarCambioDeEstado compra={compra} accion={dialogo?.tipo === 'confirmar' || dialogo?.tipo === 'anular' ? dialogo.tipo : null} alCerrar={cerrar} />
    </>
  )
}

function Encabezado({ compra }: { compra: CompraCompleta }) {
  return (
    <div className="mb-4">
      <Link
        to={RUTA_COMPRAS}
        className="inline-flex min-h-11 items-center gap-1 text-[13px] font-semibold text-dorado-oscuro no-underline hover:text-cafe sm:min-h-7"
      >
        <ArrowLeft aria-hidden="true" className="size-4" />
        Volver a compras
      </Link>
      <div className="flex flex-wrap items-center gap-x-3 gap-y-1">
        <h2 className="font-serif text-[26px] leading-tight font-semibold">Compra {compra.numero}</h2>
        <PastillaCompra estado={compra.estado} />
      </div>
      <p className="text-[14px] text-gris">
        {compra.proveedor.nombre} · {fechaCorta(compra.fecha)}
        {compra.numeroDocumento && <> · Doc. {compra.numeroDocumento}</>}
      </p>
    </div>
  )
}

function EstadoDeLaCompra({ compra }: { compra: CompraCompleta }) {
  if (compra.estado === 'confirmada' && compra.confirmadaEn) {
    return (
      <div className="mb-5">
        <Aviso tono="exito">Confirmada el {fechaHora(compra.confirmadaEn)}: sus pares ya están en el inventario. Ya no se puede cambiar.</Aviso>
      </div>
    )
  }
  if (compra.estado === 'anulada' && compra.anuladaEn) {
    return (
      <div className="mb-5">
        <Aviso tono="info">Anulada el {fechaHora(compra.anuladaEn)}. Si se había confirmado, sus pares ya salieron del inventario.</Aviso>
      </div>
    )
  }
  return null
}

type PropsTallas = { compra: CompraCompleta; alCorregir: (grupo: GrupoProducto) => void }

function TallasDeLaCompra({ compra, alCorregir }: PropsTallas) {
  const grupos = agruparPorProducto(compra.tallas)
  const borrador = compra.estado === 'borrador'

  return (
    <Tarjeta titulo="Tallas" icono={ListChecks}>
      {grupos.length === 0 ? (
        <p className="py-8 text-center text-gris">
          {borrador ? 'Todavía no hay tallas. Usa “Agregar tallas” para escanear o buscar los productos.' : 'Esta compra no tiene tallas.'}
        </p>
      ) : (
        <div className="flex flex-col gap-5">
          {grupos.map((grupo) => (
            <GrupoDeProducto key={grupo.productoId} compraId={compra.id} grupo={grupo} editable={borrador} alCorregir={() => alCorregir(grupo)} />
          ))}
          <div className="flex flex-wrap items-baseline justify-end gap-x-6 gap-y-1 border-t border-borde-suave pt-4">
            <span className="text-gris">{textoPares(compra.pares)}</span>
            <span className="text-[15px]">
              Total <span className="font-serif text-[22px] font-semibold tabular-nums">{quetzales(compra.total)}</span>
            </span>
          </div>
        </div>
      )}
    </Tarjeta>
  )
}

type PropsGrupo = { compraId: number; grupo: GrupoProducto; editable: boolean; alCorregir: () => void }

function GrupoDeProducto({ compraId, grupo, editable, alCorregir }: PropsGrupo) {
  return (
    <section aria-label={grupo.producto}>
      <div className="mb-2 flex items-center gap-3">
        <MiniaturaProducto url={grupo.urlMiniatura} />
        <div className="min-w-0 flex-1">
          <div className="font-semibold">{grupo.producto}</div>
          <div className="text-[13px] text-gris">
            <span className="font-mono tracking-wide">{grupo.codigo}</span> · {textoPares(grupo.pares)} · {quetzales(grupo.subtotal)}
          </div>
        </div>
        {editable && (
          <Boton variante="fantasma" icono={<Pencil aria-hidden="true" className="size-4" />} requiereConexion onClick={alCorregir}>
            Corregir
            <span className="sr-only"> las tallas de {grupo.producto}</span>
          </Boton>
        )}
      </div>
      <div className="overflow-x-auto">
        <table className="w-full border-collapse text-sm">
          <caption className="sr-only">Tallas de {grupo.producto} en la compra</caption>
          <thead>
            <tr className="border-b border-borde-suave text-left text-[11px] tracking-[0.08em] text-[#7A7168] uppercase">
              {ENCABEZADOS_TALLAS.map((encabezado) => (
                <th key={encabezado} scope="col" className="px-3 py-2 font-semibold whitespace-nowrap">
                  {encabezado}
                </th>
              ))}
              {editable && (
                <th scope="col" className="px-3 py-2">
                  <span className="sr-only">Acciones</span>
                </th>
              )}
            </tr>
          </thead>
          <tbody className="[&>tr]:border-b [&>tr]:border-borde-suave [&>tr:last-child]:border-0">
            {grupo.lineas.map((linea) => (
              <FilaLinea key={linea.varianteId} compraId={compraId} linea={linea} editable={editable} />
            ))}
          </tbody>
        </table>
      </div>
    </section>
  )
}

function FilaLinea({ compraId, linea, editable }: { compraId: number; linea: LineaCompra; editable: boolean }) {
  const fijar = useFijarTallasCompra(compraId)
  const [error, setError] = useState<string | null>(null)
  const caro = costoSuperaPrecio(linea.costoUnitario, linea.precioVenta)

  const quitar = async () => {
    setError(null)
    try {
      await fijar.mutateAsync([{ varianteId: linea.varianteId, cantidad: 0, costoUnitario: 0 }])
      notificar(`${linea.producto} talla ${linea.talla}: quitada de la compra.`)
    } catch (e) {
      setError(mensajeDeError(e))
    }
  }

  return (
    <tr>
      <th scope="row" className="px-3 py-2.5 text-left font-normal">
        <span className="text-[15px] font-bold tabular-nums">{linea.talla}</span>
        <span className="ml-2 font-mono text-xs text-gris">{linea.sku}</span>
        {error && (
          <span role="alert" className="mt-1 block text-xs font-semibold text-red-700">
            {error}
          </span>
        )}
      </th>
      <td className="px-3 py-2.5 tabular-nums">{linea.cantidad}</td>
      <td className="px-3 py-2.5 whitespace-nowrap tabular-nums">
        {quetzales(linea.costoUnitario)}
        {caro && (
          <span className="mt-0.5 flex items-center gap-1 text-xs font-semibold text-[#8A4B0F]">
            <TriangleAlert aria-hidden="true" className="size-3.5" />
            Más que su precio de venta ({quetzales(linea.precioVenta)})
          </span>
        )}
      </td>
      <td className="px-3 py-2.5 font-semibold whitespace-nowrap tabular-nums">{quetzales(linea.subtotal)}</td>
      {editable && (
        <td className="px-3 py-1 text-right">
          <BotonIcono
            icono={Trash2}
            etiqueta={`Quitar la talla ${linea.talla} de ${linea.producto}`}
            peligro
            requiereConexion
            disabled={fijar.isPending}
            onClick={() => void quitar()}
          />
        </td>
      )}
    </tr>
  )
}

type PropsConfirmar = { compra: CompraCompleta; accion: 'confirmar' | 'anular' | null; alCerrar: () => void }

/** Confirmar mete los pares al inventario; anular una confirmada los saca. Las dos piden confirmación. */
function ConfirmarCambioDeEstado({ compra, accion, alCerrar }: PropsConfirmar) {
  const cambiar = useCambiarEstadoCompra(compra.id)
  const [error, setError] = useState<string | null>(null)
  const cerrar = () => {
    setError(null)
    alCerrar()
  }

  const ejecutar = async () => {
    if (!accion) return
    setError(null)
    try {
      await cambiar.mutateAsync(accion === 'confirmar' ? 'confirmacion' : 'anulacion')
      notificar(accion === 'confirmar' ? `Compra ${compra.numero} confirmada: ${textoPares(compra.pares)} al inventario.` : `Compra ${compra.numero} anulada.`)
      cerrar()
    } catch (e) {
      setError(mensajeDeError(e))
    }
  }

  return (
    <DialogoConfirmacion
      abierto={accion !== null}
      alCerrar={cerrar}
      titulo={accion === 'confirmar' ? `¿Confirmar la compra ${compra.numero}?` : `¿Anular la compra ${compra.numero}?`}
      textoConfirmar={accion === 'confirmar' ? 'Confirmar compra' : 'Anular'}
      alConfirmar={() => void ejecutar()}
      procesando={cambiar.isPending}
      error={error}
    >
      {accion === 'confirmar' ? (
        <p>
          Entrarán <strong>{textoPares(compra.pares)}</strong> al inventario por <strong>{quetzales(compra.total)}</strong> y se recalculará el costo
          promedio de cada talla. Después ya no se puede cambiar; solo anular.
        </p>
      ) : compra.estado === 'confirmada' ? (
        <p>
          Saldrán <strong>{textoPares(compra.pares)}</strong> del inventario y se quitará su costo del promedio. Si ya se vendieron o se sacaron pares de
          alguna talla, no se podrá anular.
        </p>
      ) : (
        <p>El borrador quedará anulado y ya no se podrá usar. El inventario no cambia.</p>
      )}
    </DialogoConfirmacion>
  )
}
