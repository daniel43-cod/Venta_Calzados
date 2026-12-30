/** Application/Compras/Proveedores/Modelos.cs. El NIT llega limpio ("576937K"). */
export type ProveedorResumen = {
  id: number
  nombre: string
  nit: string | null
  telefono: string | null
  correo: string | null
  direccion: string | null
  activo: boolean
}

/** Domain/Compras/EstadoCompra.cs. */
export type EstadoCompra = 'borrador' | 'confirmada' | 'anulada'

type Referencia = { id: number; nombre: string }

/** Application/Compras/Registro/Modelos.cs. Fecha sin hora ("2026-12-29"); total con IVA. */
export type CompraResumen = {
  id: number
  numero: string
  fecha: string
  proveedor: Referencia
  numeroDocumento: string | null
  pares: number
  total: number
  estado: EstadoCompra
}

export type LineaCompra = {
  varianteId: number
  productoId: number
  producto: string
  codigo: string
  talla: number
  sku: string
  urlMiniatura: string | null
  precioVenta: number
  cantidad: number
  costoUnitario: number
  subtotal: number
}

export type CompraCompleta = CompraResumen & {
  creadoEn: string
  confirmadaEn: string | null
  anuladaEn: string | null
  tallas: LineaCompra[]
}

/** Lo que se puede agregar a una compra: productos activos con sus tallas activas. */
export type TallaParaCompra = { varianteId: number; talla: number; sku: string; codigoBarras: string | null; precioVenta: number }

export type ProductoParaCompra = {
  productoId: number
  nombre: string
  codigo: string
  marca: string
  urlMiniatura: string | null
  tallas: TallaParaCompra[]
}

export type SolicitudCompra = { proveedorId: number; fecha: string; numeroDocumento: string | null }

/** Cantidad 0 quita la talla del borrador. */
export type SolicitudTallaCompra = { varianteId: number; cantidad: number; costoUnitario: number }

export type FiltroCompra = 'vigentes' | EstadoCompra

export type ConsultaCompras = { pagina: number; busqueda: string; filtro: FiltroCompra }
