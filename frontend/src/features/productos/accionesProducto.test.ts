import { describe, expect, it } from 'vitest'
import { PIDE_CONFIRMACION, accionDeEstado, accionDePublicacion, estadoDeDetalle, motivoParaNoPublicar } from './accionesProducto.ts'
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

describe('estadoDeDetalle', () => {
  it('cuenta las tallas activas del detalle para las mismas reglas de la lista', () => {
    const talla = (id: number, activo: boolean) => ({
      id,
      talla: { id, numero: 38 + id },
      sku: `RX-${38 + id}`,
      codigoBarras: null,
      origenCodigoBarras: null,
      precio: 450,
      existenciaMinima: 1,
      medidas: { largoPlantillaCm: null, altoCm: null, anchoCm: null, descripcion: null },
      activo,
    })
    const detalle = {
      ...producto(),
      descripcion: null,
      precioBase: 450,
      pesoLb: null,
      publicadoEn: null,
      imagenes: [],
      variantes: [talla(1, true), talla(2, false)],
    }

    expect(estadoDeDetalle(detalle)).toEqual({ id: 1, nombre: 'Runner Xtreme', publicado: false, activo: true, variantesActivas: 1 })
    expect(motivoParaNoPublicar(estadoDeDetalle({ ...detalle, variantes: [talla(2, false)] }))).toBe('necesita al menos una talla activa')
  })
})
