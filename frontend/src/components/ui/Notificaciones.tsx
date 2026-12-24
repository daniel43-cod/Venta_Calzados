import { CircleCheck, X } from 'lucide-react'
import { useNotificaciones } from '../../lib/notificaciones.ts'

/** Avisos de éxito abajo a la derecha. Se anuncian a los lectores de pantalla sin interrumpir. */
export function Notificaciones() {
  const { notificaciones, quitar } = useNotificaciones()

  return (
    <div role="status" aria-live="polite" className="pointer-events-none fixed right-4 bottom-4 z-50 flex w-[min(92vw,360px)] flex-col gap-2">
      {notificaciones.map((n) => (
        <div
          key={n.id}
          className="pointer-events-auto flex items-center gap-2.5 rounded-xl border border-green-200 bg-white py-1.5 pr-1.5 pl-3.5 text-sm font-semibold text-green-800 shadow-[0_8px_24px_rgba(26,23,20,0.12)] motion-safe:animate-aparecer"
        >
          <CircleCheck aria-hidden="true" className="size-4.5 shrink-0" />
          <span className="flex-1">{n.texto}</span>
          <button
            type="button"
            onClick={() => quitar(n.id)}
            aria-label="Cerrar aviso"
            className="flex size-9 cursor-pointer items-center justify-center rounded-lg text-gris hover:bg-crema"
          >
            <X aria-hidden="true" className="size-4" />
          </button>
        </div>
      ))}
    </div>
  )
}
