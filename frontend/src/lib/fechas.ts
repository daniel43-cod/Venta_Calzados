import { ZONA_HORARIA } from './reglas.ts'

const formatoFechaLarga = new Intl.DateTimeFormat('es-GT', { weekday: 'long', day: 'numeric', month: 'long', timeZone: ZONA_HORARIA })
const formatoHora = new Intl.DateTimeFormat('es-GT', { hour: 'numeric', hourCycle: 'h23', timeZone: ZONA_HORARIA })

const HORA_INICIO_TARDE = 12
const HORA_INICIO_NOCHE = 19

/** "lunes, 21 de diciembre", en hora de Guatemala. */
export function fechaLarga(fecha: Date = new Date()): string {
  return formatoFechaLarga.format(fecha)
}

/** Saludo según la hora de Guatemala. */
export function saludo(fecha: Date = new Date()): string {
  const hora = Number(formatoHora.format(fecha))
  if (hora < HORA_INICIO_TARDE) return 'Buenos días'
  if (hora < HORA_INICIO_NOCHE) return 'Buenas tardes'
  return 'Buenas noches'
}

const formatoFechaHora = new Intl.DateTimeFormat('es-GT', {
  day: 'numeric',
  month: 'short',
  year: 'numeric',
  hour: '2-digit',
  minute: '2-digit',
  hourCycle: 'h23',
  timeZone: ZONA_HORARIA,
})

/** "29 dic 2026, 13:14", en hora de Guatemala (la API manda la fecha en UTC). */
export function fechaHora(fecha: string | Date): string {
  return formatoFechaHora.format(typeof fecha === 'string' ? new Date(fecha) : fecha)
}
