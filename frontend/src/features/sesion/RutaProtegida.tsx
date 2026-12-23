import { useEffect } from 'react'
import { Navigate, Outlet, useLocation } from 'react-router'
import { Cargando } from '../../components/ui/Cargando.tsx'
import { useAlmacenSesion } from './almacenSesion.ts'
import { renovarSesion } from './servicioSesion.ts'

export const RUTA_INICIO_SESION = '/admin/iniciar-sesion'

/** Al abrir o recargar la app el token no existe (vive en memoria): se recupera con la cookie de renovación. */
export function useRestaurarSesion(): void {
  const estado = useAlmacenSesion((s) => s.estado)
  useEffect(() => {
    if (estado === 'verificando') {
      void renovarSesion()
    }
  }, [estado])
}

/** Rutas del panel: sin sesión se va al inicio de sesión y, al entrar, se regresa a donde iba. */
export function RutaProtegida() {
  const estado = useAlmacenSesion((s) => s.estado)
  const ubicacion = useLocation()
  useRestaurarSesion()

  if (estado === 'verificando') {
    return <Cargando pantallaCompleta texto="Abriendo el panel…" />
  }
  if (estado === 'anonima') {
    return <Navigate to={RUTA_INICIO_SESION} replace state={{ desde: ubicacion.pathname + ubicacion.search }} />
  }
  return <Outlet />
}
