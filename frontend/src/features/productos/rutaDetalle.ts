/** El id de la dirección (/admin/productos/15): un entero positivo, o null si no lo es (entonces la página no existe). */
export function idDeProducto(texto: string | undefined): number | null {
  if (texto === undefined || !/^\d+$/.test(texto)) return null
  const id = Number(texto)
  return Number.isSafeInteger(id) && id > 0 ? id : null
}

/** Lo que la lista le pasa al detalle al abrir un producto: sus filtros, para volver a la misma página de la lista. */
export type EstadoDesdeLista = { filtros: string }

export function estadoDesdeLista(filtros: string): EstadoDesdeLista {
  return { filtros }
}

/**
 * Los filtros con los que se vuelve a la lista. El estado de la navegación puede traer cualquier cosa (o nada, si se
 * abrió el enlace directo): solo se aceptan parámetros de búsqueda ("?pagina=2&marcaId=3"), nunca otra dirección.
 */
export function filtrosParaVolver(estado: unknown): string {
  if (typeof estado !== 'object' || estado === null || !('filtros' in estado)) return ''
  const { filtros } = estado
  return typeof filtros === 'string' && filtros.startsWith('?') && !filtros.includes('#') ? filtros : ''
}
