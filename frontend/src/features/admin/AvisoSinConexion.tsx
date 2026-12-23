import { WifiOff } from 'lucide-react'
import { useEnLinea } from '../../lib/conexion.ts'

/** Sin internet el panel es de solo lectura: se avisa arriba de cada pantalla. */
export function AvisoSinConexion() {
  const enLinea = useEnLinea()
  if (enLinea) {
    return null
  }

  return (
    <div role="status" className="mb-5 flex items-center gap-2.5 rounded-xl border border-amber-300 bg-amber-50 px-4 py-3 text-sm font-semibold text-amber-900">
      <WifiOff aria-hidden="true" className="size-4.5 shrink-0" />
      Sin conexión. Puedes consultar, pero no guardar cambios hasta que vuelva el internet.
    </div>
  )
}
