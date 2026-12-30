import type { LineaCompra } from './tipos.ts'

export type GrupoProducto = {
  productoId: number
  producto: string
  codigo: string
  urlMiniatura: string | null
  lineas: LineaCompra[]
  pares: number
  subtotal: number
}

/** Las tallas de la compra agrupadas por producto, en el orden en que llegan (la API ya las ordena por nombre y talla). */
export function agruparPorProducto(lineas: readonly LineaCompra[]): GrupoProducto[] {
  const grupos = new Map<number, GrupoProducto>()
  for (const linea of lineas) {
    const grupo = grupos.get(linea.productoId) ?? {
      productoId: linea.productoId,
      producto: linea.producto,
      codigo: linea.codigo,
      urlMiniatura: linea.urlMiniatura,
      lineas: [],
      pares: 0,
      subtotal: 0,
    }
    grupo.lineas.push(linea)
    grupo.pares += linea.cantidad
    // Centavos enteros: sumar decimales de JavaScript deja restos (0.1 + 0.2).
    grupo.subtotal = Math.round(grupo.subtotal * 100 + linea.subtotal * 100) / 100
    grupos.set(linea.productoId, grupo)
  }
  return [...grupos.values()]
}
