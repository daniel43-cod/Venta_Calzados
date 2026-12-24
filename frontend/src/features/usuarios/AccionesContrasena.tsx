import { Check, Copy, WandSparkles } from 'lucide-react'
import { useEffect, useState } from 'react'
import { Boton } from '../../components/ui/Boton.tsx'
import { generarContrasena } from '../../lib/contrasenas.ts'

const DURACION_AVISO_COPIADO_MS = 2500

type EstadoCopia = 'nada' | 'copiada' | 'fallo'

type Props = {
  contrasena: string
  alGenerar: (contrasena: string) => void
}

/**
 * Ayudas opcionales junto a la contraseña: generar una segura y copiarla para entregarla.
 * Quien prefiera puede seguir escribiéndola a mano.
 */
export function AccionesContrasena({ contrasena, alGenerar }: Props) {
  const [copia, setCopia] = useState<EstadoCopia>('nada')

  useEffect(() => {
    if (copia === 'nada') return
    const temporizador = setTimeout(() => setCopia('nada'), DURACION_AVISO_COPIADO_MS)
    return () => clearTimeout(temporizador)
  }, [copia])

  const copiar = async () => {
    try {
      await navigator.clipboard.writeText(contrasena)
      setCopia('copiada')
    } catch {
      // El navegador puede negar el portapapeles (permiso o conexión sin HTTPS): se avisa para copiarla a mano.
      setCopia('fallo')
    }
  }

  return (
    <div className="-mt-1 flex flex-wrap items-center gap-2">
      <Boton variante="secundario" icono={<WandSparkles aria-hidden="true" className="size-4" />} onClick={() => alGenerar(generarContrasena())}>
        Generar contraseña
      </Boton>
      <Boton
        variante="fantasma"
        icono={copia === 'copiada' ? <Check aria-hidden="true" className="size-4" /> : <Copy aria-hidden="true" className="size-4" />}
        disabled={contrasena.length === 0}
        onClick={() => void copiar()}
      >
        {copia === 'copiada' ? 'Copiada' : 'Copiar'}
      </Boton>
      <span role="status" className="text-xs font-semibold text-red-700">
        {copia === 'fallo' ? 'No se pudo copiar. Selecciónala y cópiala a mano.' : ''}
      </span>
    </div>
  )
}
