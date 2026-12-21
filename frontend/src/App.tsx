import { BrowserRouter, Route, Routes } from 'react-router'
import { AdminLayout } from './features/admin/AdminLayout.tsx'
import { PuntoDeVenta } from './features/admin/PuntoDeVenta.tsx'
import { TiendaInicio } from './features/tienda/TiendaInicio.tsx'

export function App() {
  return (
    <BrowserRouter>
      <Routes>
        <Route path="/" element={<TiendaInicio />} />
        <Route path="/admin" element={<AdminLayout />}>
          <Route path="punto-de-venta" element={<PuntoDeVenta />} />
        </Route>
      </Routes>
    </BrowserRouter>
  )
}
