import type { ReactNode } from 'react'

/** Tarjeta que contiene un listado (tabla + paginación), con el estilo de los bocetos. */
export function TarjetaListado({ children }: { children: ReactNode }) {
  return (
    <div className="overflow-hidden rounded-2xl border border-borde-suave bg-white shadow-[0_1px_2px_rgba(26,23,20,0.04),0_8px_24px_rgba(26,23,20,0.06)]">
      {children}
    </div>
  )
}

/** Tabla con encabezados en versalitas grises, como el carrito del punto de venta. */
export function Tabla({ etiqueta, encabezados, children }: { etiqueta: string; encabezados: readonly ReactNode[]; children: ReactNode }) {
  return (
    <div className="overflow-x-auto">
      <table className="w-full border-collapse text-sm">
        <caption className="sr-only">{etiqueta}</caption>
        <thead>
          <tr className="border-b border-borde-suave text-left text-[11px] tracking-[0.08em] text-[#7A7168] uppercase">
            {encabezados.map((encabezado, i) => (
              <th key={i} scope="col" className="px-4 py-3 font-semibold whitespace-nowrap last:text-right">
                {encabezado}
              </th>
            ))}
          </tr>
        </thead>
        <tbody className="[&>tr]:border-b [&>tr]:border-borde-suave [&>tr:last-child]:border-0 [&>tr:hover]:bg-hueso">{children}</tbody>
      </table>
    </div>
  )
}

/** Mensaje dentro de la tarjeta cuando el listado está vacío. */
export function ListadoVacio({ children }: { children: ReactNode }) {
  return <p className="px-4 py-12 text-center text-gris">{children}</p>
}
