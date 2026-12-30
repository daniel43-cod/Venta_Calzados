/** Estado de una talla (Domain/Inventario/EstadoExistencia.cs): lo calcula la API. */
export type EstadoExistencia = 'disponible' | 'bajoMinimo' | 'agotado'

/** Tipos de movimiento que existen hoy; venta y devolución llegan con el punto de venta. */
export type TipoMovimiento = 'compra' | 'ajuste' | 'anulacion'

/** El costo llega en null a quien no tiene inventario.ver_costos. */
export type ExistenciaTalla = {
  varianteId: number
  talla: number
  sku: string
  cantidad: number
  existenciaMinima: number
  estado: EstadoExistencia
  activa: boolean
  costoPromedio: number | null
}

/** Un producto con sus tallas visibles: las activas y las inactivas a las que aún les quedan pares. */
export type ExistenciasProducto = {
  productoId: number
  nombre: string
  codigo: string
  marca: string
  activo: boolean
  urlMiniatura: string | null
  totalPares: number
  tallas: ExistenciaTalla[]
}

export type MovimientoResumen = {
  id: number
  fecha: string
  tipo: TipoMovimiento
  cantidad: number
  existenciaDespues: number
  costoUnitario: number | null
  motivo: string | null
  usuario: string
}

/** El filtro de la pantalla: todos, o solo los productos con alguna talla bajo mínimo o agotada. */
export type FiltroExistencia = 'todos' | 'bajoMinimo' | 'agotado'

export type ConsultaInventario = { pagina: number; busqueda: string; filtro: FiltroExistencia }

/** Domain/Inventario/TipoAjuste.cs: en conteo, la cantidad son los pares contados. */
export type TipoAjuste = 'entrada' | 'salida' | 'conteo'

export type SolicitudAjuste = { tipo: TipoAjuste; cantidad: number; motivo: string }

/** Cómo quedó la talla: pares después y cuántos entraron (+) o salieron (−). */
export type AjusteRegistrado = { existenciaDespues: number; diferencia: number }

/** GET /inventario/existencias-bajas: la alerta del Inicio (las tallas con mínimo 0 no avisan). */
export type ResumenExistenciasBajas = { agotadas: number; bajoMinimo: number; tallas: TallaPorReponer[] }

/** Una talla que hay que volver a comprar; llegan primero las agotadas y después las de menos pares. */
export type TallaPorReponer = {
  productoId: number
  producto: string
  urlMiniatura: string | null
  varianteId: number
  talla: number
  sku: string
  cantidad: number
  existenciaMinima: number
  estado: EstadoExistencia
}

/** GET /inventario/revisiones/ultima: null si todavía no se ha revisado nunca. */
export type EstadoRevisionInventario = { ultima: RevisionInventario | null }

/** Una revisión del inventario: la nocturna (sin usuario) o la que alguien pidió desde el panel. */
export type RevisionInventario = {
  id: number
  realizadaEn: string
  automatica: boolean
  realizadaPor: string | null
  tallasRevisadas: number
  diferencias: DiferenciaInventario[]
}

/** Una talla que no cuadró: sus pares guardados contra lo que suman sus movimientos y lo que dejó el último. */
export type DiferenciaInventario = {
  productoId: number
  producto: string
  varianteId: number
  talla: number
  sku: string
  existencia: number
  sumaMovimientos: number
  ultimaExistenciaDespues: number | null
}
