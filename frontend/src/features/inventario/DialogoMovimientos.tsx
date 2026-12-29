import { SlidersHorizontal } from 'lucide-react'
import { useState } from 'react'
import { Aviso } from '../../components/ui/Aviso.tsx'
import { Boton } from '../../components/ui/Boton.tsx'
import { Cargando } from '../../components/ui/Cargando.tsx'
import { Dialogo } from '../../components/ui/Dialogo.tsx'
import { Paginacion } from '../../components/ui/Paginacion.tsx'
import { ListadoVacio, Tabla } from '../../components/ui/Tabla.tsx'
import { mensajeDeError } from '../../lib/api.ts'
import { quetzales } from '../../lib/dinero.ts'
import { fechaHora } from '../../lib/fechas.ts'
import { tieneAlguno, usePerfil } from '../sesion/perfil.ts'
import { Permisos } from '../sesion/permisos.ts'
import { useMovimientos } from './api.ts'
import { cantidadConSigno, TEXTO_TIPO_MOVIMIENTO, textoExistencia } from './existencia.ts'
import { FormularioAjuste } from './FormularioAjuste.tsx'
import type { ExistenciaTalla, MovimientoResumen } from './tipos.ts'

/**
 * La talla cuyo historial se muestra, con el nombre de su producto para el título. Quien abre el diálogo le pasa la
 * existencia más reciente que tenga (tras un ajuste cambia), o la que tenía al abrirlo.
 */
export type HistorialAbierto = { producto: string; existencia: ExistenciaTalla }

type Props = { historial: HistorialAbierto | null; alCerrar: () => void }

/**
 * Historial de movimientos de una talla. Con inventario.ajustar, desde aquí también se ajusta: el diálogo cambia al
 * formulario y, al guardar, vuelve al historial ya actualizado.
 */
export function DialogoMovimientos({ historial, alCerrar }: Props) {
  const [ajustando, setAjustando] = useState(false)
  const puedeAjustar = tieneAlguno(usePerfil(), [Permisos.InventarioAjustar])
  const cerrar = () => {
    setAjustando(false)
    alCerrar()
  }
  const nombre = historial ? `${historial.producto} · talla ${historial.existencia.talla}` : ''

  return (
    <Dialogo
      abierto={historial !== null}
      alCerrar={cerrar}
      ancho="amplio"
      titulo={ajustando ? `Ajustar ${nombre}` : nombre}
      descripcion={historial && <Descripcion existencia={historial.existencia} />}
    >
      {historial &&
        (ajustando ? (
          <FormularioAjuste existencia={historial.existencia} alTerminar={() => setAjustando(false)} alCancelar={() => setAjustando(false)} />
        ) : (
          <div className="flex flex-col gap-4">
            {puedeAjustar && (
              <Boton
                variante="secundario"
                className="self-end"
                icono={<SlidersHorizontal aria-hidden="true" className="size-4.5" />}
                requiereConexion
                onClick={() => setAjustando(true)}
              >
                Ajustar existencia
              </Boton>
            )}
            <Movimientos varianteId={historial.existencia.varianteId} />
          </div>
        ))}
    </Dialogo>
  )
}

function Descripcion({ existencia }: { existencia: ExistenciaTalla }) {
  return (
    <>
      Existencia: <strong className="font-semibold text-tinta">{textoExistencia(existencia)}</strong>
      {existencia.costoPromedio !== null && (
        <>
          {' · '}Costo promedio: <strong className="font-semibold text-tinta tabular-nums">{quetzales(existencia.costoPromedio)}</strong>
        </>
      )}
    </>
  )
}

/** Se monta solo con el diálogo abierto: cada talla empieza en la página 1. */
function Movimientos({ varianteId }: { varianteId: number }) {
  const [pagina, setPagina] = useState(1)
  const movimientos = useMovimientos(varianteId, pagina)

  if (movimientos.isPending) return <Cargando texto="Cargando historial…" />
  if (movimientos.isError) return <Aviso tono="error">No se pudo cargar el historial. {mensajeDeError(movimientos.error)}</Aviso>
  if (movimientos.data.elementos.length === 0) {
    return <ListadoVacio>Esta talla todavía no tiene movimientos. Entrarán pares con la primera compra.</ListadoVacio>
  }

  const conCostos = movimientos.data.elementos.some((m) => m.costoUnitario !== null)
  const encabezados = ['Fecha', 'Movimiento', 'Pares', 'Quedaron', ...(conCostos ? ['Costo'] : []), 'Quién']
  return (
    <div className="-mx-6 -mb-5">
      <Tabla etiqueta="Historial de movimientos" encabezados={encabezados}>
        {movimientos.data.elementos.map((movimiento) => (
          <FilaMovimiento key={movimiento.id} movimiento={movimiento} conCostos={conCostos} />
        ))}
      </Tabla>
      <Paginacion
        pagina={movimientos.data.numeroPagina}
        totalPaginas={movimientos.data.totalPaginas}
        total={movimientos.data.total}
        nombres={{ uno: 'movimiento', varios: 'movimientos' }}
        alCambiar={setPagina}
      />
    </div>
  )
}

function FilaMovimiento({ movimiento, conCostos }: { movimiento: MovimientoResumen; conCostos: boolean }) {
  const entra = movimiento.cantidad > 0
  return (
    <tr>
      <td className="px-4 py-2.5 whitespace-nowrap tabular-nums">{fechaHora(movimiento.fecha)}</td>
      <td className="px-4 py-2.5">
        <div className="font-semibold">{TEXTO_TIPO_MOVIMIENTO[movimiento.tipo]}</div>
        {movimiento.motivo && <div className="text-[13px] text-gris">{movimiento.motivo}</div>}
      </td>
      <td className={`px-4 py-2.5 font-semibold tabular-nums ${entra ? 'text-green-800' : 'text-[#9A3412]'}`}>
        <span aria-hidden="true">{cantidadConSigno(movimiento.cantidad)}</span>
        <span className="sr-only">{`${entra ? 'Entraron' : 'Salieron'} ${Math.abs(movimiento.cantidad)}`}</span>
      </td>
      <td className="px-4 py-2.5 tabular-nums">{movimiento.existenciaDespues}</td>
      {conCostos && (
        <td className="px-4 py-2.5 whitespace-nowrap tabular-nums">
          {movimiento.costoUnitario === null ? '—' : quetzales(movimiento.costoUnitario)}
        </td>
      )}
      <td className="px-4 py-2.5 text-right whitespace-nowrap">{movimiento.usuario}</td>
    </tr>
  )
}
