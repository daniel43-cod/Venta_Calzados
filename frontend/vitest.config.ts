import { defineConfig } from 'vitest/config'

// Pruebas de la lógica del front (reglas, esquemas, cliente HTTP). Corren en Node, sin navegador ni plugins.
export default defineConfig({
  test: {
    environment: 'node',
    include: ['src/**/*.test.ts'],
    restoreMocks: true,
    unstubGlobals: true,
  },
})
