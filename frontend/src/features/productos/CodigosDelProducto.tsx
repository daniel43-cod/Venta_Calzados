import { Boton } from '../../components/ui/Boton.tsx'
import type { CodigoDelProducto } from './variantes.ts'

type Props = {
  codigos: readonly CodigoDelProducto[]
  /** El código que tiene escrito el campo, para marcar su botón. */
  actual: string
  alElegir: (codigo: CodigoDelProducto) => void
  className?: string
}

/**
 * Botones para poner el código de barras que ya llevan otras tallas del producto (el de la caja que comparten),
 * sin volver a escanearlo. No muestra nada si ninguna talla tiene código.
 */
export function CodigosDelProducto({ codigos, actual, alElegir, className = '' }: Props) {
  if (codigos.length === 0) return null
  return (
    <div className={`flex flex-wrap items-center gap-2 ${className}`} role="group" aria-label="Usar el código de otras tallas">
      <span className="text-sm text-gris">Usar el que ya tiene:</span>
      {codigos.map((existente) => (
        <Boton
          key={existente.codigo}
          variante="secundario"
          aria-pressed={actual === existente.codigo}
          title={existente.codigo}
          onClick={() => alElegir(existente)}
        >
          {existente.tallas.length === 1 ? 'Talla' : 'Tallas'} {existente.tallas.join(', ')}
        </Boton>
      ))}
    </div>
  )
}
