import { Barcode, LoaderCircle } from 'lucide-react'
import type { ComponentProps } from 'react'
import { Campo } from '../../components/ui/Campo.tsx'
import { mensajeDeError } from '../../lib/api.ts'
import { useEnLinea } from '../../lib/conexion.ts'
import { CODIGO_BARRAS_LONGITUD_MAXIMA } from '../../lib/reglas.ts'
import { useGenerarCodigoBarras } from './api.ts'

type Props = Omit<ComponentProps<typeof Campo>, 'accesorio' | 'anchoAccesorio'> & {
  /** Llega un código interno libre (EAN-13 con prefijo 2) que todavía no se guarda en ninguna talla. */
  alGenerar: (codigo: string) => void
  alFallarGenerar: (mensaje: string) => void
}

/**
 * Código de barras de una talla: se escanea el de la caja (el lector escribe el número) o se pide uno al sistema
 * con "Generar". Lo demás (registro en el formulario, etiqueta, ayuda) lo pone quien lo usa.
 */
export function CampoCodigoBarras({ alGenerar, alFallarGenerar, ...campo }: Props) {
  const generar = useGenerarCodigoBarras()
  const enLinea = useEnLinea()

  const pedirCodigo = async () => {
    try {
      const { codigo } = await generar.mutateAsync()
      alGenerar(codigo)
    } catch (error) {
      alFallarGenerar(mensajeDeError(error))
    }
  }

  return (
    <Campo
      inputMode="numeric"
      autoComplete="off"
      spellCheck={false}
      maxLength={CODIGO_BARRAS_LONGITUD_MAXIMA}
      {...campo}
      anchoAccesorio="texto"
      accesorio={
        <button
          type="button"
          onClick={pedirCodigo}
          disabled={generar.isPending || !enLinea}
          title={enLinea ? undefined : 'Sin conexión: no se pueden generar códigos'}
          aria-label="Generar código de barras"
          className="inline-flex h-11 min-w-20 cursor-pointer items-center justify-center gap-1.5 rounded-r-[10px] px-3 text-[13px] font-bold text-dorado-oscuro hover:bg-crema focus-visible:outline-2 focus-visible:outline-dorado disabled:cursor-not-allowed disabled:opacity-55"
        >
          {generar.isPending ? <LoaderCircle aria-hidden="true" className="size-4 animate-spin" /> : <Barcode aria-hidden="true" className="size-4" />}
          Generar
        </button>
      }
    />
  )
}
