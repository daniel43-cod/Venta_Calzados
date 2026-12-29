import type { TallaResumen } from '../catalogo/tipos.ts'

type TallaElegida = { tallaId: number }

/**
 * Posición en la que entra una talla para que la lista siga ordenada de menor a mayor número
 * (así se leen y así quedan los SKU). Las tallas que ya no se conocen se tratan como más chicas.
 */
export function posicionParaTalla(elegidas: readonly TallaElegida[], nueva: TallaResumen, tallas: readonly TallaResumen[]): number {
  const numeroDe = (id: number) => tallas.find((t) => t.id === id)?.numero ?? Number.NEGATIVE_INFINITY
  const posicion = elegidas.findIndex((elegida) => numeroDe(elegida.tallaId) > nueva.numero)
  return posicion === -1 ? elegidas.length : posicion
}

/** La existencia mínima escrita en "Aplicar a todas": un entero de 0 al máximo, o null si no es válida. */
export function existenciaMinimaEscrita(texto: string, maxima: number): number | null {
  if (!/^\d+$/.test(texto.trim())) return null
  const valor = Number(texto)
  return valor <= maxima ? valor : null
}
