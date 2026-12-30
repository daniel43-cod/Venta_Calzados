import { ShieldCheck } from 'lucide-react'
import { Link } from 'react-router'
import { Aviso } from '../../components/ui/Aviso.tsx'
import { Boton } from '../../components/ui/Boton.tsx'
import { Cargando } from '../../components/ui/Cargando.tsx'
import { Tarjeta } from '../../components/ui/Tarjeta.tsx'
import { mensajeDeError } from '../../lib/api.ts'
import { useRevisarInventario, useRevisionInventario } from './api.ts'
import { rutaInventario } from './consulta.ts'
import { textoDiferencia, textoQuienYCuando, textoResultado } from './revision.ts'
import type { RevisionInventario } from './tipos.ts'

/**
 * Revisión del inventario en el Inicio (solo administración, `inventario.revisar`): si los pares guardados de cada
 * talla cuadran con sus movimientos. Corre sola cada noche; "Revisar ahora" no espera a la noche. No corrige nada.
 */
export function TarjetaRevisionInventario() {
  const estado = useRevisionInventario()
  const revisar = useRevisarInventario()

  return (
    <Tarjeta
      titulo="Revisión del inventario"
      icono={ShieldCheck}
      acciones={
        <Boton variante="secundario" cargando={revisar.isPending} onClick={() => revisar.mutate()} requiereConexion>
          Revisar ahora
        </Boton>
      }
    >
      <div className="flex flex-col gap-3">
        {revisar.isError && <Aviso tono="error">No se pudo revisar el inventario. {mensajeDeError(revisar.error)}</Aviso>}
        {estado.isPending ? (
          <Cargando texto="Cargando la última revisión…" />
        ) : estado.isError ? (
          <Aviso tono="error">No se pudo cargar la última revisión. {mensajeDeError(estado.error)}</Aviso>
        ) : estado.data.ultima === null ? (
          <p className="text-sm text-gris">Todavía no se ha revisado. La primera revisión automática corre esta noche, o toca «Revisar ahora».</p>
        ) : (
          <Resultado revision={estado.data.ultima} />
        )}
      </div>
    </Tarjeta>
  )
}

function Resultado({ revision }: { revision: RevisionInventario }) {
  const cuadra = revision.diferencias.length === 0

  return (
    <>
      <Aviso tono={cuadra ? 'exito' : 'error'}>
        <p className="font-semibold">{textoResultado(revision)}</p>
        <p>{textoQuienYCuando(revision)}.</p>
      </Aviso>
      {!cuadra && (
        <>
          <ul className="divide-y divide-borde-suave">
            {revision.diferencias.map((diferencia) => (
              <li key={diferencia.varianteId}>
                <Link
                  to={rutaInventario('todos', diferencia.sku)}
                  className="flex min-h-11 flex-col justify-center py-2 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-dorado"
                >
                  <span className="text-sm font-semibold text-tinta">
                    {diferencia.producto} · talla {diferencia.talla}
                  </span>
                  <span className="text-xs text-gris">{textoDiferencia(diferencia)}</span>
                </Link>
              </li>
            ))}
          </ul>
          <p className="text-xs text-gris">
            Un ajuste no lo arregla: la diferencia indica un error que hay que investigar. Avísale al desarrollador.
          </p>
        </>
      )}
    </>
  )
}
