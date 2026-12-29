// Solo el número: el símbolo de moneda de Intl trae un espacio que cambia según el navegador; la Q va pegada como en los bocetos.
const formatoMonto = new Intl.NumberFormat('es-GT', { minimumFractionDigits: 2, maximumFractionDigits: 2 })

/** "Q1,250.00", como en los bocetos del punto de venta. */
export function quetzales(monto: number): string {
  return `Q${formatoMonto.format(monto)}`
}

/** Un precio, o el rango cuando las tallas cuestan distinto ("Q350.00 – Q450.00"); null si no hay precios. */
export function rangoDePrecios(minimo: number | null, maximo: number | null): string | null {
  if (minimo === null || maximo === null) return null
  return minimo === maximo ? quetzales(minimo) : `${quetzales(minimo)} – ${quetzales(maximo)}`
}
