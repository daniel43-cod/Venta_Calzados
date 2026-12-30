import { Outlet } from 'react-router'
import { Pestanas } from '../../components/ui/Pestanas.tsx'
import { EncabezadoPagina } from '../admin/EncabezadoPagina.tsx'
import { PATRON_DETALLE_COMPRA, RUTA_COMPRAS, RUTA_PROVEEDORES } from './rutasCompras.ts'

/** Pestañas del boceto (docs/03): Compras · Proveedores. El detalle de una compra marca la pestaña Compras. */
const PESTANAS = [
  { texto: 'Compras', ruta: RUTA_COMPRAS, tambienEn: PATRON_DETALLE_COMPRA },
  { texto: 'Proveedores', ruta: RUTA_PROVEEDORES },
] as const

/** Sección Compras: todo exige compras.gestionar; anular una compra confirmada exige además compras.anular. */
export function SeccionCompras() {
  return (
    <>
      <EncabezadoPagina titulo="Compras" />
      <Pestanas pestanas={PESTANAS} />
      <Outlet />
    </>
  )
}
