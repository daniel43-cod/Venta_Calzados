import { LoaderCircle } from 'lucide-react'

/** Indicador de carga a pantalla completa o dentro de una sección. */
export function Cargando({ texto = 'Cargando…', pantallaCompleta = false }: { texto?: string; pantallaCompleta?: boolean }) {
  return (
    <div role="status" className={`flex items-center justify-center gap-2.5 text-gris ${pantallaCompleta ? 'min-h-screen' : 'py-12'}`}>
      <LoaderCircle aria-hidden="true" className="size-5 animate-spin text-dorado" />
      {texto}
    </div>
  )
}
