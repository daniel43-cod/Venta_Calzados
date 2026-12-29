import { Outlet } from 'react-router'
import { Pestanas } from '../../components/ui/Pestanas.tsx'
import { EncabezadoPagina } from '../admin/EncabezadoPagina.tsx'

export const RUTA_PRODUCTOS = '/admin/productos'
export const RUTA_NUEVO_PRODUCTO = `${RUTA_PRODUCTOS}/nuevo`
/** Solo con número: /admin/productos/marcas no es el detalle de un producto. */
const PATRON_DETALLE_PRODUCTO = /^\/admin\/productos\/\d+\/?$/

export function rutaDetalleProducto(id: number): string {
  return `${RUTA_PRODUCTOS}/${id}`
}

const PESTANAS = [
  { texto: 'Productos', ruta: RUTA_PRODUCTOS, tambienEn: PATRON_DETALLE_PRODUCTO },
  { texto: 'Marcas', ruta: `${RUTA_PRODUCTOS}/marcas` },
  { texto: 'Categorías', ruta: `${RUTA_PRODUCTOS}/categorias` },
  { texto: 'Tallas', ruta: `${RUTA_PRODUCTOS}/tallas` },
] as const

/** Las pestañas de la sección; el detalle de un producto las muestra sin el título "Productos", como en el boceto. */
export function PestanasCatalogo() {
  return <Pestanas pestanas={PESTANAS} />
}

/** Sección Productos: todas sus pestañas se ven con productos.ver; los cambios piden productos.gestionar. */
export function SeccionCatalogo() {
  return (
    <>
      <EncabezadoPagina titulo="Productos" />
      <PestanasCatalogo />
      <Outlet />
    </>
  )
}
