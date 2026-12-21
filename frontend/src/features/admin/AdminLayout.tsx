import { NavLink, Outlet } from 'react-router'

type Opcion = { texto: string; ruta: string }

const grupos: { titulo: string; opciones: Opcion[] }[] = [
  {
    titulo: 'Vender',
    opciones: [
      { texto: 'Inicio', ruta: '/admin' },
      { texto: 'Punto de venta', ruta: '/admin/punto-de-venta' },
      { texto: 'Ventas', ruta: '/admin/ventas' },
    ],
  },
  {
    titulo: 'Catálogo',
    opciones: [
      { texto: 'Productos', ruta: '/admin/productos' },
      { texto: 'Inventario', ruta: '/admin/inventario' },
      { texto: 'Compras', ruta: '/admin/compras' },
    ],
  },
  {
    titulo: 'Administración',
    opciones: [
      { texto: 'Reportes', ruta: '/admin/reportes' },
      { texto: 'Usuarios', ruta: '/admin/usuarios' },
    ],
  },
]

/** Menú lateral con la costura punteada dorada de los bocetos. Los íconos se agregan en la entrega 0. */
export function AdminLayout() {
  return (
    <div className="flex min-h-screen">
      <nav aria-label="Menú del panel" className="flex w-62 shrink-0 bg-espresso p-3.5 text-hueso">
        <div className="flex flex-1 flex-col gap-1 rounded-2xl border border-dashed border-[#8A6A3A] px-2.5 pt-4.5 pb-3">
          <div className="flex items-center gap-3 px-1.5 pb-4">
            <div className="flex size-10.5 items-center justify-center rounded-full border-[1.5px] border-dorado font-serif text-[22px] font-semibold text-dorado-claro">
              Z
            </div>
            <div>
              <div className="font-serif text-[19px] leading-tight font-semibold">[NOMBRE]</div>
              <div className="text-[11px] tracking-[0.14em] text-arena uppercase">Calzado · Purulhá</div>
            </div>
          </div>
          {grupos.map((grupo) => (
            <div key={grupo.titulo} className="flex flex-col gap-1">
              <div className="px-3 pt-3.5 pb-1.5 text-[11px] font-semibold tracking-[0.14em] text-arena uppercase">
                {grupo.titulo}
              </div>
              {grupo.opciones.map((opcion) => (
                <NavLink
                  key={opcion.ruta}
                  to={opcion.ruta}
                  end
                  className={({ isActive }) =>
                    `flex h-11 items-center gap-3 rounded-[10px] px-3 no-underline ${
                      isActive ? 'bg-crema font-semibold text-tinta' : 'text-[#EDE3D3] hover:bg-white/5'
                    }`
                  }
                >
                  {opcion.texto}
                </NavLink>
              ))}
            </div>
          ))}
        </div>
      </nav>
      <main className="min-w-0 flex-1 px-7 py-6">
        <Outlet />
      </main>
    </div>
  )
}
