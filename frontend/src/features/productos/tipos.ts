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

/** Lo que se usa de la respuesta al crear (la API devuelve el detalle completo). */
export type ProductoCreado = { id: number; nombre: string; codigo: string }

/** De dónde salió el código de barras de una variante (Zapateria.Domain/Catalogo/OrigenCodigoBarras.cs). */
export type OrigenCodigoBarras = 'fabricante' | 'manual' | 'generado'

export type MedidasVariante = {
  largoPlantillaCm: number | null
  altoCm: number | null
  anchoCm: number | null
  descripcion: string | null
}

/** Una talla del producto (Application/Catalogo/Productos/Modelos.cs, VarianteDetalle). */
export type VarianteDetalle = {
  id: number
  talla: { id: number; numero: number }
  sku: string
  codigoBarras: string | null
  origenCodigoBarras: OrigenCodigoBarras | null
  precio: number
  existenciaMinima: number
  medidas: MedidasVariante
  activo: boolean
}

/** Foto activa, con URLs firmadas que vencen: no se guardan, se piden de nuevo con el detalle. */
export type ImagenDetalle = { id: number; orden: number; esPrincipal: boolean; miniaturaUrl: string; grandeUrl: string }

/** El producto completo. Toda operación de edición de la API lo devuelve actualizado. */
export type ProductoDetalle = {
  id: number
  nombre: string
  codigo: string
  marca: Referencia
  categoria: Referencia
  genero: Genero
  descripcion: string | null
  precioBase: number
  pesoLb: number | null
  publicado: boolean
  publicadoEn: string | null
  activo: boolean
  imagenes: ImagenDetalle[]
  variantes: VarianteDetalle[]
}

/** PUT /productos/{id}: los datos generales (SolicitudProducto). */
export type SolicitudProducto = {
  nombre: string
  codigo: string
  marcaId: number
  categoriaId: number
  genero: Genero
  descripcion: string | null
  precioBase: number
  pesoLb: number | null
}

/** PUT /productos/{id}/variantes/{varianteId} (SolicitudVariante). */
export type SolicitudVariante = {
  sku: string
  codigoBarras: string | null
  origenCodigoBarras: OrigenCodigoBarras | null
  precio: number
  existenciaMinima: number
  largoPlantillaCm: number | null
  altoCm: number | null
  anchoCm: number | null
  descripcionMedidas: string | null
}

/** POST /productos/{id}/variantes: sin precio, cada talla nueva toma el precio base. */
export type SolicitudAgregarVariantes = {
  tallaIds: number[]
  precio: number | null
  existenciaMinima: number
  /** El mismo para todas las tallas nuevas; null = uno generado distinto para cada una. */
  codigoBarras: string | null
  origenCodigoBarras: OrigenCodigoBarras | null
}

/** PUT /productos/{id}/variantes/precio: el mismo precio para varias tallas. */
export type SolicitudPrecioVariantes = { varianteIds: number[]; precio: number }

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
