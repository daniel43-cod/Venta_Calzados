import { CODIGO_BARRAS_LONGITUD_MAXIMA, CODIGO_BARRAS_LONGITUD_MINIMA, LONGITUD_EAN13 } from '../../lib/reglas.ts'

// Mismas reglas y mensajes que Zapateria.Domain/Catalogo/CodigoBarras.cs y ReglasVariante.CodigoBarrasValido.

/** De dónde sale el código al crear un producto (OrigenCodigoBarras de la API; "manual" no se usa aquí). */
export const ORIGENES_CODIGO_BARRAS = ['fabricante', 'generado'] as const
export type OrigenCodigoBarras = (typeof ORIGENES_CODIGO_BARRAS)[number]

const SOLO_DIGITOS = /^\d+$/

export const MENSAJE_CODIGO_BARRAS = `El código de barras lleva de ${CODIGO_BARRAS_LONGITUD_MINIMA} a ${CODIGO_BARRAS_LONGITUD_MAXIMA} dígitos, solo números.`
export const MENSAJE_EAN13 = 'El código de 13 dígitos no es un EAN-13 válido; revisa que esté bien escrito.'

/** Dígito verificador EAN-13: los 12 primeros con pesos 1 y 3 alternados, llevados a la decena siguiente. */
export function digitoVerificadorEan13(doceDigitos: string): number {
  const suma = [...doceDigitos].reduce((total, digito, i) => total + Number(digito) * (i % 2 === 0 ? 1 : 3), 0)
  return (10 - (suma % 10)) % 10
}

/** Qué está mal en un código escrito o escaneado, o null si sirve. Vacío es válido: es opcional. */
export function problemaDeCodigoBarras(codigo: string): string | null {
  const limpio = codigo.trim()
  if (limpio === '') return null
  if (!SOLO_DIGITOS.test(limpio) || limpio.length < CODIGO_BARRAS_LONGITUD_MINIMA || limpio.length > CODIGO_BARRAS_LONGITUD_MAXIMA) {
    return MENSAJE_CODIGO_BARRAS
  }
  if (limpio.length === LONGITUD_EAN13 && Number(limpio[12]) !== digitoVerificadorEan13(limpio.slice(0, 12))) return MENSAJE_EAN13
  return null
}
