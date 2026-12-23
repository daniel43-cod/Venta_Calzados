import { UserRound } from 'lucide-react'
import { Link } from 'react-router'
import { Tarjeta } from '../../components/ui/Tarjeta.tsx'
import { usePerfil } from '../sesion/perfil.ts'
import { EncabezadoPagina } from './EncabezadoPagina.tsx'

/** Inicio del panel. El resumen del día (ventas, existencias bajas) llega en la entrega 4. */
export function InicioPanel() {
  const perfil = usePerfil()

  return (
    <>
      <EncabezadoPagina titulo={perfil ? `Hola, ${perfil.nombre}` : 'Inicio'} />
      <Tarjeta titulo="Tu cuenta" icono={UserRound} className="max-w-xl">
        <p className="text-sm text-gris">
          Entraste como <strong className="text-tinta">{perfil?.rol.nombre}</strong>. En el menú verás las secciones de tu rol.
        </p>
        <Link to="/admin/mi-cuenta" className="mt-3 inline-flex min-h-11 items-center text-sm font-semibold text-dorado-oscuro underline-offset-4 hover:underline">
          Ver mis datos y cambiar mi contraseña
        </Link>
      </Tarjeta>
    </>
  )
}
