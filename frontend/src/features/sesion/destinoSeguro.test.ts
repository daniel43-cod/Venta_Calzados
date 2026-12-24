import { describe, expect, it } from 'vitest'
import { destinoSeguro, RUTA_PANEL } from './destinoSeguro.ts'

describe('destinoSeguro', () => {
  it('regresa a la ruta del panel de donde venía', () => {
    expect(destinoSeguro({ desde: '/admin/usuarios/roles?estado=todos' })).toBe('/admin/usuarios/roles?estado=todos')
  })

  it.each([
    ['otro sitio', 'https://sitio-malicioso.com/admin/'],
    ['ruta relativa al protocolo', '//sitio-malicioso.com/admin/'],
    ['la tienda', '/'],
    ['prefijo parecido', '/administrador'],
    ['no es texto', 42],
  ])('ignora %s y va al inicio del panel', (_caso, desde) => {
    expect(destinoSeguro({ desde })).toBe(RUTA_PANEL)
  })

  it('sin estado va al inicio del panel', () => {
    expect(destinoSeguro(null)).toBe(RUTA_PANEL)
    expect(destinoSeguro(undefined)).toBe(RUTA_PANEL)
  })
})
