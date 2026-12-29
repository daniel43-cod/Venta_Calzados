import { Link, matchPath, useLocation } from 'react-router'

export type Pestana = {
  texto: string
  ruta: string
  /** Otras direcciones que también la marcan, como el detalle de un elemento de la lista. */
  tambienEn?: RegExp
}

/** Pestañas de una sección del panel, como en los bocetos: subrayado dorado en la activa. */
export function Pestanas({ pestanas }: { pestanas: readonly Pestana[] }) {
  const { pathname } = useLocation()

  return (
    <nav aria-label="Pestañas de la sección" className="mb-5 flex gap-1 overflow-x-auto overflow-y-hidden border-b border-borde [scrollbar-width:none]">
      {pestanas.map((pestana) => {
        const enSuRuta = matchPath({ path: pestana.ruta, end: true }, pathname) !== null
        const activa = enSuRuta || (pestana.tambienEn?.test(pathname) ?? false)
        return (
          <Link
            key={pestana.ruta}
            to={pestana.ruta}
            // "page" solo en su propia ruta; en el detalle, la pestaña es la sección actual, no la página.
            aria-current={enSuRuta ? 'page' : activa ? 'true' : undefined}
            className={`-mb-px flex min-h-11 shrink-0 items-center border-b-2 px-4 text-[15px] font-semibold no-underline ${
              activa ? 'border-dorado text-tinta' : 'border-transparent text-gris hover:text-tinta'
            }`}
          >
            {pestana.texto}
          </Link>
        )
      })}
    </nav>
  )
}
