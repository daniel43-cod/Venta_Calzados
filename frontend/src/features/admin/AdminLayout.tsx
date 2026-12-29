import { LogOut, Menu as IconoMenu, X } from 'lucide-react'
import { useState } from 'react'
import { NavLink, Outlet, useLocation, useNavigate } from 'react-router'
import { LimiteDeErrores } from '../../components/LimiteDeErrores.tsx'
import { tieneAlguno, usePerfil } from '../sesion/perfil.ts'
import { RUTA_INICIO_SESION } from '../sesion/RutaProtegida.tsx'
import { cerrarSesion } from '../sesion/servicioSesion.ts'
import type { PerfilUsuario } from '../sesion/tipos.ts'
import { Notificaciones } from '../../components/ui/Notificaciones.tsx'
import { AvisoSinConexion } from './AvisoSinConexion.tsx'
import { MENU, RUTA_INICIO_PANEL, type GrupoMenu } from './menu.ts'

function gruposVisibles(perfil: PerfilUsuario | undefined): GrupoMenu[] {
  return MENU.map((grupo) => ({
    ...grupo,
    opciones: grupo.opciones.filter((opcion) => !opcion.permisos || tieneAlguno(perfil, opcion.permisos)),
  })).filter((grupo) => grupo.opciones.length > 0)
}

function iniciales(perfil: PerfilUsuario): string {
  return `${perfil.nombre.charAt(0)}${perfil.apellido.charAt(0)}`.toUpperCase()
}

function Marca() {
  return (
    <div className="flex items-center gap-3 px-1.5 pb-4">
      <div className="flex size-10.5 items-center justify-center rounded-full border-[1.5px] border-dorado font-serif text-[22px] font-semibold text-dorado-claro">
        C
      </div>
      <div>
        <div className="font-serif text-[19px] leading-tight font-semibold">Ceniza</div>
        <div className="text-[11px] tracking-[0.14em] text-arena uppercase">Calzado · Purulhá</div>
      </div>
    </div>
  )
}

function UsuarioDelMenu({ perfil, alNavegar }: { perfil: PerfilUsuario; alNavegar: () => void }) {
  const navegar = useNavigate()
  const salir = async () => {
    await cerrarSesion()
    await navegar(RUTA_INICIO_SESION, { replace: true })
  }

  return (
    <div className="mt-auto flex items-center gap-1 border-t border-dashed border-[#4A3F33] px-1 pt-3">
      <NavLink
        to="/admin/mi-cuenta"
        onClick={alNavegar}
        className="flex min-h-11 min-w-0 flex-1 items-center gap-2.5 rounded-[10px] px-1.5 no-underline hover:bg-white/5"
      >
        <span aria-hidden="true" className="flex size-9 shrink-0 items-center justify-center rounded-full bg-dorado text-[13px] font-bold text-tinta">
          {iniciales(perfil)}
        </span>
        <span className="min-w-0">
          <span className="block truncate text-[13px] font-semibold text-hueso">
            {perfil.nombre} {perfil.apellido}
          </span>
          <span className="block truncate text-xs text-arena">{perfil.rol.nombre}</span>
        </span>
      </NavLink>
      <button
        type="button"
        onClick={() => void salir()}
        aria-label="Cerrar sesión"
        title="Cerrar sesión"
        className="flex size-11 shrink-0 cursor-pointer items-center justify-center rounded-[10px] text-[#C9A86A] hover:bg-white/5 focus-visible:outline-2 focus-visible:outline-dorado"
      >
        <LogOut aria-hidden="true" className="size-5" strokeWidth={1.7} />
      </button>
    </div>
  )
}

/** Panel con el menú lateral de los bocetos (negro cálido con costura punteada dorada), filtrado por permisos. */
export function AdminLayout() {
  const perfil = usePerfil()
  const [menuAbierto, setMenuAbierto] = useState(false)
  const cerrarMenu = () => setMenuAbierto(false)
  const { pathname } = useLocation()

  return (
    <div className="flex min-h-screen">
      <a href="#contenido" className="sr-only focus:not-sr-only focus:absolute focus:top-2 focus:left-2 focus:z-50 focus:rounded-lg focus:bg-white focus:p-3">
        Saltar al contenido
      </a>

      {menuAbierto && <div aria-hidden="true" onClick={cerrarMenu} className="fixed inset-0 z-30 bg-tinta/50 lg:hidden" />}

      <nav
        id="menu-panel"
        aria-label="Menú del panel"
        className={`fixed inset-y-0 left-0 z-40 flex w-62 shrink-0 bg-tinta p-3.5 text-hueso transition-transform lg:sticky lg:top-0 lg:h-screen lg:translate-x-0 ${
          menuAbierto ? 'translate-x-0' : 'max-lg:invisible -translate-x-full'
        }`}
      >
        <div className="flex flex-1 flex-col gap-1 overflow-y-auto rounded-2xl border border-dashed border-[#8A6A3A] px-2.5 pt-4.5 pb-3">
          <Marca />
          {gruposVisibles(perfil).map((grupo) => (
            <div key={grupo.titulo} className="flex flex-col gap-1">
              <div className="px-3 pt-3.5 pb-1.5 text-[11px] font-semibold tracking-[0.14em] text-arena uppercase">{grupo.titulo}</div>
              {grupo.opciones.map(({ texto, ruta, icono: Icono }) => (
                <NavLink
                  key={ruta}
                  to={ruta}
                  end={ruta === RUTA_INICIO_PANEL}
                  onClick={cerrarMenu}
                  className={({ isActive }) =>
                    `group flex h-11 items-center gap-3 rounded-[10px] px-3 no-underline ${
                      isActive ? 'bg-crema font-semibold text-tinta' : 'text-[#EDE3D3] hover:bg-white/5'
                    }`
                  }
                >
                  <Icono aria-hidden="true" className="size-5 text-[#C9A86A] group-aria-[current=page]:text-dorado-oscuro" strokeWidth={1.7} />
                  {texto}
                </NavLink>
              ))}
            </div>
          ))}
          {perfil && <UsuarioDelMenu perfil={perfil} alNavegar={cerrarMenu} />}
        </div>
      </nav>

      <div className="flex min-w-0 flex-1 flex-col">
        <header className="flex items-center gap-3 border-b border-borde-suave px-4 py-2 lg:hidden">
          <button
            type="button"
            onClick={() => setMenuAbierto((abierto) => !abierto)}
            aria-expanded={menuAbierto}
            aria-controls="menu-panel"
            aria-label={menuAbierto ? 'Cerrar menú' : 'Abrir menú'}
            className="flex size-11 cursor-pointer items-center justify-center rounded-[10px] text-tinta hover:bg-crema"
          >
            {menuAbierto ? <X aria-hidden="true" /> : <IconoMenu aria-hidden="true" />}
          </button>
          <span className="font-serif text-lg font-semibold">Ceniza</span>
        </header>
        <main id="contenido" className="min-w-0 flex-1 px-5 py-6 lg:px-7">
          <AvisoSinConexion />
          {/* Si una sección no carga, el menú sigue funcionando y al ir a otra se vuelve a intentar. */}
          <LimiteDeErrores ruta={pathname}>
            <Outlet />
          </LimiteDeErrores>
        </main>
      </div>
      <Notificaciones />
    </div>
  )
}
