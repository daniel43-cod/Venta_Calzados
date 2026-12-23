import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'
import tailwindcss from '@tailwindcss/vite'
import { VitePWA } from 'vite-plugin-pwa'
import { CACHE_LECTURAS_API } from './src/lib/cacheLecturas.ts'

export default defineConfig({
  plugins: [
    react(),
    tailwindcss(),
    VitePWA({
      registerType: 'autoUpdate',
      manifest: {
        name: 'Calzados Ceniza',
        short_name: 'Ceniza',
        lang: 'es-GT',
        theme_color: '#2B1F17',
        background_color: '#FAF8F4',
        display: 'standalone',
        icons: [{ src: '/favicon.svg', sizes: 'any', type: 'image/svg+xml' }],
      },
      workbox: {
        // Sin conexión: la app abre y muestra lo último consultado; nunca guarda operaciones pendientes.
        // Al cerrar sesión esta caché se borra para no dejar datos en el equipo.
        runtimeCaching: [
          {
            urlPattern: ({ url, request }) => url.pathname.startsWith('/api/') && request.method === 'GET',
            handler: 'NetworkFirst',
            options: { cacheName: CACHE_LECTURAS_API, networkTimeoutSeconds: 5 },
          },
        ],
      },
    }),
  ],
  server: {
    proxy: {
      '/api': 'http://localhost:5080',
    },
  },
})
