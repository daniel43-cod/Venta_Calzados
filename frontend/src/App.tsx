import { lazy, Suspense, type ReactNode } from 'react'
import { BrowserRouter, Route, Routes, useLocation } from 'react-router'
import { LimiteDeErrores } from './components/LimiteDeErrores.tsx'
import { Cargando } from './components/ui/Cargando.tsx'
import { Permisos } from './features/sesion/permisos.ts'
import { RequierePermiso } from './features/sesion/RequierePermiso.tsx'
import { RutaProtegida } from './features/sesion/RutaProtegida.tsx'

// Carga diferida: la tienda no descarga el panel y cada sección del panel se descarga al entrar.
const TiendaInicio = lazy(() => import('./features/tienda/TiendaInicio.tsx').then((m) => ({ default: m.TiendaInicio })))
const PaginaInicioSesion = lazy(() => import('./features/sesion/PaginaInicioSesion.tsx').then((m) => ({ default: m.PaginaInicioSesion })))
const AdminLayout = lazy(() => import('./features/admin/AdminLayout.tsx').then((m) => ({ default: m.AdminLayout })))
const InicioPanel = lazy(() => import('./features/admin/InicioPanel.tsx').then((m) => ({ default: m.InicioPanel })))
const MiCuenta = lazy(() => import('./features/mi-cuenta/MiCuenta.tsx').then((m) => ({ default: m.MiCuenta })))
const NoEncontrada = lazy(() => import('./features/admin/NoEncontrada.tsx').then((m) => ({ default: m.NoEncontrada })))
const SeccionUsuarios = lazy(() => import('./features/usuarios/SeccionUsuarios.tsx').then((m) => ({ default: m.SeccionUsuarios })))
const InicioSeccionUsuarios = lazy(() => import('./features/usuarios/SeccionUsuarios.tsx').then((m) => ({ default: m.InicioSeccionUsuarios })))
const ListaUsuarios = lazy(() => import('./features/usuarios/ListaUsuarios.tsx').then((m) => ({ default: m.ListaUsuarios })))
const ListaRoles = lazy(() => import('./features/usuarios/ListaRoles.tsx').then((m) => ({ default: m.ListaRoles })))
const SeccionCatalogo = lazy(() => import('./features/catalogo/SeccionCatalogo.tsx').then((m) => ({ default: m.SeccionCatalogo })))
const ListaMarcas = lazy(() => import('./features/catalogo/PestanasCatalogo.tsx').then((m) => ({ default: m.ListaMarcas })))
const ListaCategorias = lazy(() => import('./features/catalogo/PestanasCatalogo.tsx').then((m) => ({ default: m.ListaCategorias })))
const ListaProductos = lazy(() => import('./features/productos/ListaProductos.tsx').then((m) => ({ default: m.ListaProductos })))
const ListaTallas = lazy(() => import('./features/catalogo/PestanasCatalogo.tsx').then((m) => ({ default: m.ListaTallas })))
const NuevoProducto = lazy(() => import('./features/productos/NuevoProducto.tsx').then((m) => ({ default: m.NuevoProducto })))
const DetalleProducto = lazy(() => import('./features/productos/DetalleProducto.tsx').then((m) => ({ default: m.DetalleProducto })))
const ListaInventario = lazy(() => import('./features/inventario/ListaInventario.tsx').then((m) => ({ default: m.ListaInventario })))
const SeccionCompras = lazy(() => import('./features/compras/SeccionCompras.tsx').then((m) => ({ default: m.SeccionCompras })))
const ListaProveedores = lazy(() => import('./features/compras/ListaProveedores.tsx').then((m) => ({ default: m.ListaProveedores })))
const ListaCompras = lazy(() => import('./features/compras/ListaCompras.tsx').then((m) => ({ default: m.ListaCompras })))
const DetalleCompra = lazy(() => import('./features/compras/DetalleCompra.tsx').then((m) => ({ default: m.DetalleCompra })))

export function App() {
  return (
    <BrowserRouter>
      <LimiteGeneral>
        <Suspense fallback={<Cargando pantallaCompleta />}>
          <Routes>
            <Route path="/" element={<TiendaInicio />} />
            <Route path="/admin/iniciar-sesion" element={<PaginaInicioSesion />} />
            <Route path="/admin" element={<RutaProtegida />}>
              <Route element={<AdminLayout />}>
                <Route index element={<InicioPanel />} />
                <Route path="mi-cuenta" element={<MiCuenta />} />
                <Route element={<RequierePermiso permisos={[Permisos.ProductosGestionar]} />}>
                  <Route path="productos/nuevo" element={<NuevoProducto />} />
                </Route>
                <Route element={<RequierePermiso permisos={[Permisos.ProductosVer, Permisos.ProductosGestionar]} />}>
                  <Route path="productos" element={<SeccionCatalogo />}>
                    <Route index element={<ListaProductos />} />
                    <Route path="marcas" element={<ListaMarcas />} />
                    <Route path="categorias" element={<ListaCategorias />} />
                    <Route path="tallas" element={<ListaTallas />} />
                  </Route>
                  {/* Fuera de SeccionCatalogo: muestra las pestañas sin el título "Productos", como en el boceto. */}
                  <Route path="productos/:id" element={<DetalleProducto />} />
                </Route>
                <Route element={<RequierePermiso permisos={[Permisos.InventarioVer]} />}>
                  <Route path="inventario" element={<ListaInventario />} />
                </Route>
                <Route element={<RequierePermiso permisos={[Permisos.ComprasGestionar]} />}>
                  <Route path="compras" element={<SeccionCompras />}>
                    <Route index element={<ListaCompras />} />
                    <Route path=":id" element={<DetalleCompra />} />
                    <Route path="proveedores" element={<ListaProveedores />} />
                  </Route>
                </Route>
                <Route element={<RequierePermiso permisos={[Permisos.UsuariosGestionar, Permisos.RolesGestionar]} />}>
                  <Route path="usuarios" element={<SeccionUsuarios />}>
                    <Route element={<RequierePermiso permisos={[Permisos.RolesGestionar]} />}>
                      <Route path="roles" element={<ListaRoles />} />
                    </Route>
                    <Route
                      index
                      element={
                        <InicioSeccionUsuarios>
                          <ListaUsuarios />
                        </InicioSeccionUsuarios>
                      }
                    />
                  </Route>
                </Route>
                <Route path="*" element={<NoEncontrada />} />
              </Route>
            </Route>
          </Routes>
        </Suspense>
      </LimiteGeneral>
    </BrowserRouter>
  )
}

/** Por si no carga el panel, el inicio de sesión o la tienda: el aviso ocupa toda la pantalla. */
function LimiteGeneral({ children }: { children: ReactNode }) {
  const { pathname } = useLocation()
  return (
    <LimiteDeErrores ruta={pathname} pantallaCompleta>
      {children}
    </LimiteDeErrores>
  )
}
