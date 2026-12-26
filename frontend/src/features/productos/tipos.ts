import type { ConsultaListado } from '../../lib/listados.ts'

/** Lista fija decidida con el dueño (Zapateria.Domain/Catalogo/Genero.cs; la API lo envía en camelCase). */
export const GENEROS = [
  { valor: 'hombre', texto: 'Hombre' },
  { valor: 'mujer', texto: 'Mujer' },
  { valor: 'unisex', texto: 'Unisex' },
  { valor: 'nino', texto: 'Niño' },
  { valor: 'nina', texto: 'Niña' },
] as const

export type Genero = (typeof GENEROS)[number]['valor']

export const VALORES_GENERO = GENEROS.map((g) => g.valor) as [Genero, ...Genero[]]

export function textoGenero(genero: Genero): string {
  return GENEROS.find((g) => g.valor === genero)?.texto ?? genero
}

/** Marca o categoría del producto, tal como la devuelve la API. */
export type Referencia = { id: number; nombre: string }

/** Un producto en la lista (Application/Catalogo/Productos/Modelos.cs, ProductoResumen). */
export type ProductoResumen = {
  id: number
  nombre: string
  codigo: string
  marca: Referencia
  categoria: Referencia
  genero: Genero
  /** Precio más bajo y más alto de las tallas activas; null si no tiene ninguna activa. */
  precioMinimo: number | null
  precioMaximo: number | null
  variantesActivas: number
  publicado: boolean
  activo: boolean
  /** URL firmada que vence: no se guarda, se pide de nuevo con la lista. */
  miniaturaUrl: string | null
}

/** Lo que se usa de la respuesta al crear; el detalle completo llega en el paso 7. */
export type ProductoCreado = { id: number; nombre: string; codigo: string }

/** Filtro de publicación; "todos" no envía el filtro. */
export type FiltroPublicacion = 'publicados' | 'no_publicados' | 'todos'

/** Filtros de la lista de productos, además de página, búsqueda y estado. */
export type ConsultaProductos = ConsultaListado & {
  marcaId: number | null
  categoriaId: number | null
  genero: Genero | null
  publicacion: FiltroPublicacion
}

export type CodigoPropuesto = { codigo: string | null }

/** Respuesta de POST /productos/codigos-barras-generados: un código interno libre para el botón "Generar". */
export type CodigoBarrasGenerado = { codigo: string }
