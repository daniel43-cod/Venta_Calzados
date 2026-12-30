import { idDeProducto } from '../productos/rutaDetalle.ts'

export const RUTA_COMPRAS = '/admin/compras'
export const RUTA_PROVEEDORES = `${RUTA_COMPRAS}/proveedores`
/** Solo con número: /admin/compras/proveedores no es el detalle de una compra. */
export const PATRON_DETALLE_COMPRA = /^\/admin\/compras\/\d+\/?$/

export function rutaDetalleCompra(id: number): string {
  return `${RUTA_COMPRAS}/${id}`
}

/** El id de la dirección (/admin/compras/15), con la misma regla que el de un producto: entero positivo o null. */
export const idDeCompra = idDeProducto
