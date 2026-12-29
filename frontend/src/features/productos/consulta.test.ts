import { describe, expect, it } from 'vitest'
import { escribirConsultaProductos, filtrosElegidos, FILTROS_SIN_ELEGIR, leerConsultaProductos, parametrosProductos } from './consulta.ts'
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

describe('consulta de productos en la dirección', () => {
  it('una dirección vacía da la lista sin filtros (activos, todos los publicados y no publicados)', () => {
    expect(leerConsultaProductos(new URLSearchParams())).toEqual({ ...sinFiltros, estado: 'activos' })
  })

  it('lo que se escribe se vuelve a leer igual', () => {
    const consulta: ConsultaProductos = {
      pagina: 3,
      busqueda: 'runner',
      estado: 'todos',
      marcaId: 5,
      categoriaId: 8,
      genero: 'nina',
      publicacion: 'publicados',
    }

    expect(leerConsultaProductos(escribirConsultaProductos(consulta))).toEqual(consulta)
  })

  it('los filtros por defecto no se escriben, para que la dirección quede corta', () => {
    expect(escribirConsultaProductos({ ...sinFiltros, estado: 'activos' }).toString()).toBe('')
  })

  it('ignora valores que no entiende', () => {
    const consulta = leerConsultaProductos(new URLSearchParams('marca=abc&categoria=-2&genero=otro&publicacion=x&pagina=0'))

    expect(consulta).toEqual({ ...sinFiltros, estado: 'activos' })
  })
})

describe('filtrosElegidos', () => {
  const porDefecto: ConsultaProductos = { ...sinFiltros, ...FILTROS_SIN_ELEGIR }

  it('en los valores por defecto no cuenta ninguno, aunque haya búsqueda o página', () => {
    expect(filtrosElegidos({ ...porDefecto, busqueda: 'runner', pagina: 3 })).toBe(0)
  })

  it('cuenta cada filtro del panel que se cambió', () => {
    expect(filtrosElegidos({ ...porDefecto, estado: 'todos', marcaId: 3, genero: 'mujer' })).toBe(3)
    expect(filtrosElegidos({ ...porDefecto, publicacion: 'publicados', categoriaId: 4 })).toBe(2)
  })
})
