/**
 * NIT de Guatemala, con la misma regla que Zapateria.Domain/Common/Nit.cs: dígitos y un verificador al final
 * (número o K) por módulo 11 de la SAT. Se escribe con guiones o espacios y se guarda limpio ("576937K").
 */
const LONGITUD_MINIMA = 2
const LONGITUD_MAXIMA = 13
const MODULO = 11
const PESO_MINIMO = 2
const VALOR_DE_K = 10

/** Sin espacios ni guiones y en mayúsculas. */
export function normalizarNit(valor: string): string {
  return valor.replace(/[\s-]/g, '').toUpperCase()
}

export function nitValido(valor: string): boolean {
  const nit = normalizarNit(valor)
  if (nit.length < LONGITUD_MINIMA || nit.length > LONGITUD_MAXIMA) return false
  const cuerpo = nit.slice(0, -1)
  return /^[0-9]+$/.test(cuerpo) && nit.slice(-1) === verificador(cuerpo)
}

/** El último dígito se multiplica por 2, el anterior por 3…; el verificador es (11 − suma mod 11) mod 11, y 10 es K. */
function verificador(cuerpo: string): string {
  const suma = [...cuerpo].reduce((total, digito, i) => total + Number(digito) * (cuerpo.length - i + PESO_MINIMO - 1), 0)
  const resultado = (MODULO - (suma % MODULO)) % MODULO
  return resultado === VALOR_DE_K ? 'K' : String(resultado)
}

/** Para mostrar: el verificador separado con guion, como en las facturas ("576937-K"). */
export function formatearNit(nit: string): string {
  return nit.length < LONGITUD_MINIMA ? nit : `${nit.slice(0, -1)}-${nit.slice(-1)}`
}
