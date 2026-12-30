import { Pastilla } from '../../components/ui/Pastilla.tsx'
import type { EstadoCompra } from './tipos.ts'

const PASTILLAS = {
  borrador: { tono: 'dorado', texto: 'Borrador' },
  confirmada: { tono: 'exito', texto: 'Confirmada' },
  anulada: { tono: 'neutro', texto: 'Anulada' },
} as const satisfies Record<EstadoCompra, { tono: 'dorado' | 'exito' | 'neutro'; texto: string }>

/** Borrador en dorado (falta confirmarla), confirmada en verde (sus pares ya entraron), anulada en gris. */
export function PastillaCompra({ estado }: { estado: EstadoCompra }) {
  const { tono, texto } = PASTILLAS[estado]
  return <Pastilla tono={tono}>{texto}</Pastilla>
}
