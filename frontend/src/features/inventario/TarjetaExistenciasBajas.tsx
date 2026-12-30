import { TriangleAlert } from 'lucide-react'
import { Link } from 'react-router'
import { Aviso } from '../../components/ui/Aviso.tsx'
import { Cargando } from '../../components/ui/Cargando.tsx'
import { Pastilla } from '../../components/ui/Pastilla.tsx'
import { Tarjeta } from '../../components/ui/Tarjeta.tsx'
import { mensajeDeError } from '../../lib/api.ts'
import { MiniaturaProducto } from '../productos/MiniaturaProducto.tsx'
import { useExistenciasBajas } from './api.ts'
import { rutaInventario } from './consulta.ts'
import { textoExistencia, textoTallas, textoTallasAgotadas, textoTallasBajoMinimo, TONO_EXISTENCIA } from './existencia.ts'
import type { ResumenExistenciasBajas } from './tipos.ts'

/** Las pastillas de los totales son enlaces: área táctil de 44 px aunque la pastilla mida menos. */
const ENLACE_PASTILLA =
  'inline-flex min-h-11 items-center rounded-full focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-dorado'

/**
 * Alerta del Inicio: tallas agotadas o bajo mínimo, primero las más urgentes. Cada fila lleva a esa talla en
 * Inventario; los totales, a Inventario con su filtro. Solo se muestra a quien tiene `inventario.ver`.
 */
export function TarjetaExistenciasBajas() {
  const alerta = useExistenciasBajas()

  return (
    <Tarjeta titulo="Existencias bajas" icono={TriangleAlert}>
      {alerta.isPending ? (
        <Cargando texto="Revisando existencias…" />
      ) : alerta.isError ? (
        <Aviso tono="error">No se pudieron revisar las existencias. {mensajeDeError(alerta.error)}</Aviso>
      ) : (
        <Contenido resumen={alerta.data} />
      )}
    </Tarjeta>
  )
}

function Contenido({ resumen }: { resumen: ResumenExistenciasBajas }) {
  const total = resumen.agotadas + resumen.bajoMinimo
  if (total === 0) {
    return <p className="text-sm text-gris">Todo en orden: ninguna talla está agotada ni bajo su existencia mínima.</p>
  }

  return (
    <>
      <div className="mb-1 flex flex-wrap gap-x-2">
        {resumen.agotadas > 0 && (
          <Link to={rutaInventario('agotado')} className={ENLACE_PASTILLA}>
            <Pastilla tono="peligro">{textoTallasAgotadas(resumen.agotadas)}</Pastilla>
          </Link>
        )}
        {resumen.bajoMinimo > 0 && (
          <Link to={rutaInventario('bajoMinimo')} className={ENLACE_PASTILLA}>
            <Pastilla tono="alerta">{textoTallasBajoMinimo(resumen.bajoMinimo)}</Pastilla>
          </Link>
        )}
      </div>
      <ul className="divide-y divide-borde-suave">
        {resumen.tallas.map((talla) => (
          <li key={talla.varianteId}>
            <Link
              to={rutaInventario('todos', talla.sku)}
              className="flex min-h-14 items-center gap-3 py-2 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-dorado"
            >
              <MiniaturaProducto url={talla.urlMiniatura} />
              <span className="min-w-0 flex-1">
                <span className="block truncate text-sm font-semibold text-tinta">{talla.producto}</span>
                <span className="block text-xs text-gris">
                  Talla {talla.talla} · mínimo {talla.existenciaMinima}
                </span>
              </span>
              <Pastilla tono={TONO_EXISTENCIA[talla.estado]}>{textoExistencia(talla)}</Pastilla>
            </Link>
          </li>
        ))}
      </ul>
      {total > resumen.tallas.length && (
        <p className="mt-2 text-xs text-gris">Y {textoTallas(total - resumen.tallas.length)} más: toca los totales de arriba para verlas en Inventario.</p>
      )}
    </>
  )
}
