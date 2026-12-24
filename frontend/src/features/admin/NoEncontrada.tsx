import { Link } from 'react-router'
import { EncabezadoPagina } from './EncabezadoPagina.tsx'

export function NoEncontrada() {
  return (
    <>
      <EncabezadoPagina titulo="Página no encontrada" />
      <p className="text-gris">Esta sección no existe o todavía no está disponible.</p>
      <Link to="/admin" className="mt-3 inline-flex min-h-11 items-center font-semibold text-dorado-oscuro underline-offset-4 hover:underline">
        Volver al inicio
      </Link>
    </>
  )
}
