import type { MedidasVariante, OrigenCodigoBarras, VarianteDetalle } from './tipos.ts'

export const TEXTO_ORIGEN: Readonly<Record<OrigenCodigoBarras, string>> = {
  fabricante: 'De fábrica',
  manual: 'A mano',
  generado: 'Generado',
}

/** Las tallas de menor a mayor, como se leen en la caja y en los SKU. */
export function variantesOrdenadas(variantes: readonly VarianteDetalle[]): VarianteDetalle[] {
  return [...variantes].sort((a, b) => a.talla.numero - b.talla.numero)
}

/** Medidas con su nombre, para que no se confundan ("Plantilla 25.5 · Alto 11 cm"); null si no tiene ninguna. */
export function textoMedidas(medidas: MedidasVariante): string | null {
  const partes = [
    ['Plantilla', medidas.largoPlantillaCm],
    ['Alto', medidas.altoCm],
    ['Ancho', medidas.anchoCm],
  ]
    .filter(([, valor]) => valor !== null)
    .map(([nombre, valor]) => `${nombre} ${valor}`)
  return partes.length === 0 ? null : `${partes.join(' · ')} cm`
}

export type ResumenTallas = { activas: number; inactivas: number; precioMinimo: number | null; precioMaximo: number | null }

/** Lo que muestran los cuadros sobre la tabla. El precio solo cuenta las tallas activas, como en la lista de productos. */
export function resumenTallas(variantes: readonly VarianteDetalle[]): ResumenTallas {
  const precios = variantes.filter((v) => v.activo).map((v) => v.precio)
  return {
    activas: precios.length,
    inactivas: variantes.length - precios.length,
    precioMinimo: precios.length === 0 ? null : Math.min(...precios),
    precioMaximo: precios.length === 0 ? null : Math.max(...precios),
  }
}
