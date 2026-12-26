import { Outlet } from 'react-router'
import { Pestanas } from '../../components/ui/Pestanas.tsx'
import { EncabezadoPagina } from '../admin/EncabezadoPagina.tsx'

export const RUTA_PRODUCTOS = '/admin/productos'

/** La pestaña Productos se agrega en el paso 6 (lista y detalle de productos). */
const PESTANAS = [
  { texto: 'Marcas', ruta: `${RUTA_PRODUCTOS}/marcas` },
  { texto: 'Categorías', ruta: `${RUTA_PRODUCTOS}/categorias` },
  { texto: 'Tallas', ruta: `${RUTA_PRODUCTOS}/tallas` },
] as const

/** Sección Productos: todas sus pestañas se ven con productos.ver; los cambios piden productos.gestionar. */
export function SeccionCatalogo() {
  return (
    <>
      <EncabezadoPagina titulo="Productos" />
      <Pestanas pestanas={PESTANAS} />
      <Outlet />
    </>
  )
}
