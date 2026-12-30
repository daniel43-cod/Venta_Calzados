import type { ProductoParaCompra } from './tipos.ts'

export type TallaEncontrada = { producto: ProductoParaCompra; varianteId: number }

/**
 * Lo escaneado (o escrito) es exactamente el código de barras o el SKU de una talla: se abre ese producto con esa
 * talla lista para escribir sus pares. Cualquier otra búsqueda deja elegir el producto de la lista.
 */
export function tallaEscaneada(productos: readonly ProductoParaCompra[], texto: string): TallaEncontrada | null {
  const codigo = texto.trim().toUpperCase()
  if (!codigo) return null
  for (const producto of productos) {
    const talla = producto.tallas.find((t) => t.codigoBarras === codigo || t.sku === codigo)
    if (talla) return { producto, varianteId: talla.varianteId }
  }
  return null
}
