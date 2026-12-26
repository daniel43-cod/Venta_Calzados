import { describe, expect, it } from 'vitest'
import { parametrosListado } from './listados.ts'

describe('parametrosListado', () => {
  it('envía página y tamaño; los activos se piden con activo=true', () => {
    expect(parametrosListado({ pagina: 2, busqueda: '', estado: 'activos' })).toBe('pagina=2&tamanoPagina=20&activo=true')
  })

  it('"todos" no envía el filtro y la búsqueda va sin espacios de los lados', () => {
    expect(parametrosListado({ pagina: 1, busqueda: '  nike ', estado: 'todos' }, 100)).toBe('pagina=1&tamanoPagina=100&busqueda=nike')
  })

  it('los inactivos se piden con activo=false', () => {
    expect(parametrosListado({ pagina: 1, busqueda: '', estado: 'inactivos' })).toContain('activo=false')
  })
})
