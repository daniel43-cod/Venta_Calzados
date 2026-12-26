import { describe, expect, it } from 'vitest'
import { PIDE_CONFIRMACION, accionDeEstado, accionDePublicacion, motivoParaNoPublicar } from './accionesProducto.ts'
import type { ProductoResumen } from './tipos.ts'

function producto(cambios: Partial<ProductoResumen> = {}): ProductoResumen {
  return {
    id: 1,
    nombre: 'Runner Xtreme',
    codigo: 'RX',
    marca: { id: 1, nombre: 'Nike' },
    categoria: { id: 1, nombre: 'Deportivo' },
    genero: 'hombre',
    precioMinimo: 450,
    precioMaximo: 450,
    variantesActivas: 2,
    publicado: false,
    activo: true,
    miniaturaUrl: null,
    ...cambios,
  }
}

describe('acciones de producto', () => {
  it('el botón de tienda en línea publica o despublica según cómo está', () => {
    expect(accionDePublicacion(producto())).toBe('publicar')
    expect(accionDePublicacion(producto({ publicado: true }))).toBe('despublicar')
    expect(accionDeEstado(producto())).toBe('desactivar')
    expect(accionDeEstado(producto({ activo: false }))).toBe('activar')
  })

  it('solo piden confirmación las que quitan el producto de la vista de los clientes', () => {
    expect(Object.entries(PIDE_CONFIRMACION).filter(([, pide]) => pide).map(([accion]) => accion)).toEqual(['despublicar', 'desactivar'])
  })

  it('no se publica un producto inactivo ni uno sin tallas activas (como en el dominio)', () => {
    expect(motivoParaNoPublicar(producto())).toBeNull()
    expect(motivoParaNoPublicar(producto({ activo: false }))).toBe('actívalo primero')
    expect(motivoParaNoPublicar(producto({ variantesActivas: 0 }))).toBe('necesita al menos una talla activa')
    expect(motivoParaNoPublicar(producto({ publicado: true, variantesActivas: 0 }))).toBeNull()
  })
})
