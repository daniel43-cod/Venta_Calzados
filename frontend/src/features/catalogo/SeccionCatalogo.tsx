import { Outlet } from 'react-router'
import { Pestanas } from '../../components/ui/Pestanas.tsx'
import { EncabezadoPagina } from '../admin/EncabezadoPagina.tsx'

export const RUTA_PRODUCTOS = '/admin/productos'
export const RUTA_NUEVO_PRODUCTO = `${RUTA_PRODUCTOS}/nuevo`

const PESTANAS = [
  { texto: 'Productos', ruta: RUTA_PRODUCTOS },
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
