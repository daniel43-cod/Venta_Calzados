import { createLucideIcon } from 'lucide-react'

/** Zapato del boceto (menú Productos); lucide no trae uno. Mismos trazos que docs/bocetos/detalle-producto.html. */
export const Zapato = createLucideIcon('Zapato', [
  ['path', { d: 'M2 17v-5l3.2-.6L7 8h3l3.6 4.3 6 1.2c1.4.3 2.4 1.4 2.4 2.7V17z', key: 'suela' }],
  ['path', { d: 'M2 17h20v1.6H2z', key: 'tacon' }],
])
