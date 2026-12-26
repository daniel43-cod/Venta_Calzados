import { describe, expect, it } from 'vitest'
import { parametrosProductos } from './consulta.ts'
import type { ConsultaProductos } from './tipos.ts'

const sinFiltros: ConsultaProductos = {
  pagina: 1,
  busqueda: '',
  estado: 'todos',
  marcaId: null,
  categoriaId: null,
  genero: null,
  publicacion: 'todos',
}

describe('parametrosProductos', () => {
  it('sin filtros solo envía la página', () => {
    expect(parametrosProductos(sinFiltros)).toBe('pagina=1&tamanoPagina=20')
  })

  it('envía cada filtro elegido como lo espera la API', () => {
    const parametros = new URLSearchParams(
      parametrosProductos({
        ...sinFiltros,
        pagina: 2,
        busqueda: ' runner ',
        estado: 'activos',
        marcaId: 3,
        categoriaId: 4,
        genero: 'nino',
        publicacion: 'no_publicados',
      }),
    )

    expect(Object.fromEntries(parametros)).toEqual({
      pagina: '2',
      tamanoPagina: '20',
      busqueda: 'runner',
      activo: 'true',
      marcaId: '3',
      categoriaId: '4',
      genero: 'nino',
      publicado: 'false',
    })
  })
})
