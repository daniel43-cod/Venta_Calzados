import { ListaCatalogo } from '../catalogo/ListaCatalogo.tsx'
import { Permisos } from '../sesion/permisos.ts'
import { apiProveedores } from './api.ts'
import { FormularioProveedor } from './FormularioProveedor.tsx'
import { formatearNit } from './nit.ts'
import { NOMBRES_PROVEEDOR } from './nombres.ts'
import type { ProveedorResumen } from './tipos.ts'

/** Proveedores: la misma lista de las pestañas del catálogo, con compras.gestionar. */
export function ListaProveedores() {
  return (
    <ListaCatalogo
      api={apiProveedores}
      nombres={NOMBRES_PROVEEDOR}
      encabezados={['Proveedor', 'NIT', 'Teléfono', 'Correo']}
      celdas={CeldasProveedor}
      nombreDe={(proveedor) => proveedor.nombre}
      buscador={{ etiqueta: 'Buscar proveedores', placeholder: 'Buscar por nombre, NIT o teléfono' }}
      Formulario={FormularioProveedor}
      efectoDesactivar="ya no se podrá elegir en compras nuevas; sus compras se conservan"
      permisoGestionar={Permisos.ComprasGestionar}
    />
  )
}

function CeldasProveedor(proveedor: ProveedorResumen) {
  return (
    <>
      <td className="px-4 py-3">
        <div className="font-semibold">{proveedor.nombre}</div>
        {proveedor.direccion && <div className="text-[13px] text-gris">{proveedor.direccion}</div>}
      </td>
      <td className="px-4 py-3 font-mono text-[13px] tracking-wide whitespace-nowrap">{proveedor.nit ? formatearNit(proveedor.nit) : <SinDato />}</td>
      <td className="px-4 py-3 whitespace-nowrap tabular-nums">{proveedor.telefono ?? <SinDato />}</td>
      <td className="px-4 py-3 break-all">{proveedor.correo ?? <SinDato />}</td>
    </>
  )
}

function SinDato() {
  return (
    <span className="text-gris">
      <span aria-hidden="true">—</span>
      <span className="sr-only">Sin dato</span>
    </span>
  )
}
