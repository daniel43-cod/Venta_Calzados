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
