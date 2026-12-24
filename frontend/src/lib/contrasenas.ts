/** Largo de las contraseñas que genera el panel: bastante más que el mínimo de 8, y todavía fácil de dictar. */
export const LONGITUD_CONTRASENA_GENERADA = 12

// Sin caracteres que se confunden al leerlos o dictarlos (0/O, 1/l/I).
const MINUSCULAS = 'abcdefghijkmnopqrstuvwxyz'
const MAYUSCULAS = 'ABCDEFGHJKLMNPQRSTUVWXYZ'
const DIGITOS = '23456789'
const TODOS = MINUSCULAS + MAYUSCULAS + DIGITOS
const RANGO_BYTE = 256

/** Índice aleatorio uniforme en [0, limite) con el generador criptográfico (descarta valores para no sesgar). */
function indiceAleatorio(limite: number): number {
  const maximoAceptable = RANGO_BYTE - (RANGO_BYTE % limite)
  const byte = new Uint8Array(1)
  do {
    crypto.getRandomValues(byte)
  } while (byte[0]! >= maximoAceptable)
  return byte[0]! % limite
}

function caracterDe(alfabeto: string): string {
  return alfabeto.charAt(indiceAleatorio(alfabeto.length))
}

/** Contraseña aleatoria con al menos una minúscula, una mayúscula y un dígito, en posiciones al azar. */
export function generarContrasena(longitud = LONGITUD_CONTRASENA_GENERADA): string {
  const caracteres = [caracterDe(MINUSCULAS), caracterDe(MAYUSCULAS), caracterDe(DIGITOS)]
  while (caracteres.length < longitud) {
    caracteres.push(caracterDe(TODOS))
  }
  // Mezcla de Fisher-Yates para que los obligatorios no queden siempre al inicio.
  for (let i = caracteres.length - 1; i > 0; i--) {
    const j = indiceAleatorio(i + 1)
    ;[caracteres[i], caracteres[j]] = [caracteres[j]!, caracteres[i]!]
  }
  return caracteres.join('')
}
