import { X } from 'lucide-react'
import { useEffect, useId, useRef, type ReactNode } from 'react'

type Props = {
  abierto: boolean
  alCerrar: () => void
  titulo: string
  descripcion?: ReactNode
  children: ReactNode
  ancho?: 'normal' | 'amplio'
}

/**
 * Ventana modal sobre el <dialog> nativo: atrapa el foco, se cierra con Esc y devuelve el foco al botón que la abrió.
 * El contenido solo se monta mientras está abierta, así cada formulario empieza limpio.
 */
export function Dialogo({ abierto, alCerrar, titulo, descripcion, children, ancho = 'normal' }: Props) {
  const referencia = useRef<HTMLDialogElement>(null)
  const idTitulo = useId()

  useEffect(() => {
    const dialogo = referencia.current
    if (!dialogo) return
    if (abierto && !dialogo.open) dialogo.showModal()
    if (!abierto && dialogo.open) dialogo.close()
  }, [abierto])

  return (
    <dialog
      ref={referencia}
      onClose={alCerrar}
      aria-labelledby={idTitulo}
      className={`m-auto max-h-[92vh] w-[min(94vw,var(--ancho))] overflow-y-auto rounded-2xl border border-borde-suave bg-white p-0 text-tinta shadow-[0_24px_60px_rgba(26,23,20,0.25)] backdrop:bg-tinta/55 ${
        ancho === 'amplio' ? '[--ancho:760px]' : '[--ancho:540px]'
      }`}
    >
      {abierto && (
        <div className="flex flex-col">
          <header className="sticky top-0 z-10 flex items-start gap-3 border-b border-borde-suave bg-white px-6 pt-5 pb-4">
            <div className="flex-1">
              <h2 id={idTitulo} className="font-serif text-[22px] font-semibold">
                {titulo}
              </h2>
              {descripcion && <div className="mt-1 text-sm text-gris">{descripcion}</div>}
            </div>
            <button
              type="button"
              onClick={alCerrar}
              aria-label="Cerrar"
              className="-mr-2 flex size-11 shrink-0 cursor-pointer items-center justify-center rounded-[10px] text-gris hover:bg-crema"
            >
              <X aria-hidden="true" className="size-5" />
            </button>
          </header>
          <div className="px-6 py-5">{children}</div>
        </div>
      )}
    </dialog>
  )
}

/** Fila de botones al pie de un formulario dentro de un diálogo. */
export function PieDialogo({ children }: { children: ReactNode }) {
  return <div className="mt-6 flex flex-wrap justify-end gap-2.5">{children}</div>
}
