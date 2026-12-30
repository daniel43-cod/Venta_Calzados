import { UserRound } from 'lucide-react'
import { Link } from 'react-router'
import { Tarjeta } from '../../components/ui/Tarjeta.tsx'
import { TarjetaExistenciasBajas } from '../inventario/TarjetaExistenciasBajas.tsx'
import { TarjetaRevisionInventario } from '../inventario/TarjetaRevisionInventario.tsx'
import { tieneAlguno, usePerfil } from '../sesion/perfil.ts'
import { Permisos } from '../sesion/permisos.ts'
import { EncabezadoPagina } from './EncabezadoPagina.tsx'

/**
 * Inicio del panel. Cada tarjeta aparece según los permisos: la alerta de existencias bajas exige `inventario.ver` y la revisión
 * del inventario, `inventario.revisar` (solo administración).
 * Las ventas del día, los pedidos y las reservas llegan con sus entregas.
 */
export function InicioPanel() {
  const perfil = usePerfil()
  const verInventario = tieneAlguno(perfil, [Permisos.InventarioVer])
  const revisarInventario = tieneAlguno(perfil, [Permisos.InventarioRevisar])

  return (
    <>
      <EncabezadoPagina titulo={perfil ? `Hola, ${perfil.nombre}` : 'Inicio'} />
      <div className="grid items-start gap-5 lg:grid-cols-2">
        {verInventario && <TarjetaExistenciasBajas />}
        {revisarInventario && <TarjetaRevisionInventario />}
        <Tarjeta titulo="Tu cuenta" icono={UserRound}>
          <p className="text-sm text-gris">
            Entraste como <strong className="text-tinta">{perfil?.rol.nombre}</strong>. En el menú verás las secciones de tu rol.
          </p>
          <Link
            to="/admin/mi-cuenta"
            className="mt-3 inline-flex min-h-11 items-center text-sm font-semibold text-dorado-oscuro underline-offset-4 hover:underline"
          >
            Ver mis datos y cambiar mi contraseña
          </Link>
        </Tarjeta>
      </div>
    </>
  )
}
