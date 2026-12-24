import { Link } from 'react-router'
import { EncabezadoPagina } from './EncabezadoPagina.tsx'

export function SinAcceso() {
  return (
    <>
      <EncabezadoPagina titulo="Sin acceso" />
      <p className="text-gris">Tu rol no tiene permiso para entrar a esta sección. Si lo necesitas, pídeselo a un administrador.</p>
      <Link to="/admin" className="mt-3 inline-flex min-h-11 items-center font-semibold text-dorado-oscuro underline-offset-4 hover:underline">
        Volver al inicio
      </Link>
    </>
  )
}
