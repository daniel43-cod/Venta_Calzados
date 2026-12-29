import { Outlet } from 'react-router'
import { Pestanas } from '../../components/ui/Pestanas.tsx'
import { EncabezadoPagina } from '../admin/EncabezadoPagina.tsx'

export const RUTA_COMPRAS = '/admin/compras'
export const RUTA_PROVEEDORES = `${RUTA_COMPRAS}/proveedores`

/** Pestañas del boceto (docs/03): Compras · Proveedores. La de Compras se agrega en el Paso 5. */
const PESTANAS = [{ texto: 'Proveedores', ruta: RUTA_PROVEEDORES }] as const

/** Sección Compras: todo exige compras.gestionar. */
export function SeccionCompras() {
  return (
    <>
      <EncabezadoPagina titulo="Compras" />
      <Pestanas pestanas={PESTANAS} />
      <Outlet />
    </>
  )
}
