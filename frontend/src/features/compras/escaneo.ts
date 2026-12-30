import type { ProductoParaCompra } from './tipos.ts'

/** varianteId 0: el código lo comparten varias tallas del producto; se escribe en la que corresponde. */
export type TallaEncontrada = { producto: ProductoParaCompra; varianteId: number }

/**
 * Lo escaneado (o escrito) es exactamente el código de barras o el SKU de una talla: se abre ese producto, con esa
 * talla lista para escribir sus pares. Si el código lo comparten varias tallas del producto (el de su caja), se abre
 * el producto sin elegir talla. Cualquier otra búsqueda deja elegir el producto de la lista.
 */
export function tallaEscaneada(productos: readonly ProductoParaCompra[], texto: string): TallaEncontrada | null {
  const codigo = texto.trim().toUpperCase()
  if (!codigo) return null
  for (const producto of productos) {
    const tallas = producto.tallas.filter((t) => t.codigoBarras === codigo || t.sku === codigo)
    if (tallas.length > 0) return { producto, varianteId: tallas.length === 1 ? tallas[0].varianteId : 0 }
  }
  return null
}
