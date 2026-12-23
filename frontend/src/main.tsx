import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { QueryClientProvider } from '@tanstack/react-query'
import { App } from './App.tsx'
import { clienteConsultas } from './lib/clienteConsultas.ts'
import { conectarSesionConApi } from './features/sesion/servicioSesion.ts'
import './index.css'

conectarSesionConApi()

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <QueryClientProvider client={clienteConsultas}>
      <App />
    </QueryClientProvider>
  </StrictMode>,
)
