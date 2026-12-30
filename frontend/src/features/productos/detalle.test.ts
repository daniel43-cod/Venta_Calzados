import { describe, expect, it } from 'vitest'
import {
  esquemaAgregarTallas,
  esquemaDatosProducto,
  esquemaPrecioTallas,
  esquemaVariante,
  solicitudAgregarTallas,
  solicitudPrecioTallas,
  solicitudProducto,
  solicitudVariante,
  valoresDeProducto,
  valoresDeVariante,
} from './esquemas.ts'
import type { ProductoDetalle, VarianteDetalle } from './tipos.ts'

// Mismas reglas que Application/Catalogo/Productos/Validadores.cs (SolicitudProducto y SolicitudVariante).

function variante(cambios: Partial<VarianteDetalle> = {}): VarianteDetalle {
  return {
    id: 7,
    talla: { id: 40, numero: 40 },
    sku: 'RX-40',
    codigoBarras: '2000000000015',
    origenCodigoBarras: 'generado',
    precio: 450,
    existenciaMinima: 1,
    medidas: { largoPlantillaCm: 25.5, altoCm: null, anchoCm: null, descripcion: null },
    activo: true,
    ...cambios,
  }
}

function producto(cambios: Partial<ProductoDetalle> = {}): ProductoDetalle {
  return {
    id: 3,
    nombre: 'Runner Xtreme',
    codigo: 'RX',
    marca: { id: 1, nombre: 'Nike' },
    categoria: { id: 2, nombre: 'Deportivo' },
    genero: 'unisex',
    descripcion: null,
    precioBase: 450,
    pesoLb: null,
    publicado: false,
    publicadoEn: null,
    activo: true,
    imagenes: [],
    variantes: [variante()],
    ...cambios,
  }
}

/** Lo que el formulario de la talla entrega después de validar, a partir de cómo la muestra. */
function datosDeVariante(original: VarianteDetalle, cambios: Record<string, unknown> = {}) {
  return esquemaVariante.parse({ ...valoresDeVariante(original), ...cambios })
}

describe('datos generales en el detalle', () => {
  it('muestra el producto en el formulario: el precio con 2 decimales y lo vacío como texto vacío', () => {
    expect(valoresDeProducto(producto({ precioBase: 450, pesoLb: 1.5 }))).toEqual({
      nombre: 'Runner Xtreme',
      codigo: 'RX',
      marcaId: 1,
      categoriaId: 2,
      genero: 'unisex',
      descripcion: '',
      precioBase: '450.00',
      pesoLb: '1.5',
    })
    expect(valoresDeProducto(producto()).pesoLb).toBe('')
  })

  it('arma la solicitud con números y null en lo opcional vacío', () => {
    const datos = esquemaDatosProducto.parse({ ...valoresDeProducto(producto()), codigo: ' ry ', precioBase: '475.50' })

    expect(solicitudProducto(datos)).toEqual({
      nombre: 'Runner Xtreme',
      codigo: 'RY',
      marcaId: 1,
      categoriaId: 2,
      genero: 'unisex',
      descripcion: null,
      precioBase: 475.5,
      pesoLb: null,
    })
  })
})

describe('editar una talla', () => {
  it('sin cambios, la solicitud repite lo que tiene la talla', () => {
    const original = variante()

    expect(solicitudVariante(datosDeVariante(original), original)).toEqual({
      sku: 'RX-40',
      codigoBarras: '2000000000015',
      origenCodigoBarras: 'generado',
      precio: 450,
      existenciaMinima: 1,
      largoPlantillaCm: 25.5,
      altoCm: null,
      anchoCm: null,
      descripcionMedidas: null,
    })
  })

  it('un código escrito o escaneado cuenta como de fábrica; uno de "Generar", como generado', () => {
    const original = variante()

    expect(solicitudVariante(datosDeVariante(original, { codigoBarras: '7501031311309', origenCodigoBarras: 'fabricante' }), original).origenCodigoBarras).toBe('fabricante')
    expect(solicitudVariante(datosDeVariante(original, { codigoBarras: '2000000000022', origenCodigoBarras: 'generado' }), original).origenCodigoBarras).toBe('generado')
  })

  it('si el código no cambió conserva su origen, también "a mano"', () => {
    const original = variante({ codigoBarras: '12345678', origenCodigoBarras: 'manual' })

    expect(valoresDeVariante(original).origenCodigoBarras).toBe('fabricante')
    expect(solicitudVariante(datosDeVariante(original), original).origenCodigoBarras).toBe('manual')
  })

  it('sin código de barras, el origen va vacío', () => {
    const original = variante()
    const solicitud = solicitudVariante(datosDeVariante(original, { codigoBarras: '' }), original)

    expect(solicitud.codigoBarras).toBeNull()
    expect(solicitud.origenCodigoBarras).toBeNull()
  })

  it('el SKU se guarda en mayúsculas y sin espacios alrededor', () => {
    expect(datosDeVariante(variante(), { sku: ' rx-40.b ' }).sku).toBe('RX-40.B')
    expect(esquemaVariante.safeParse({ ...valoresDeVariante(variante()), sku: 'RX 40' }).success).toBe(false)
  })

  it('las medidas son opcionales: si se escriben, mayores que cero y hasta 100 cm con 2 decimales', () => {
    const base = valoresDeVariante(variante())
    const valida = (largoPlantillaCm: string) => esquemaVariante.safeParse({ ...base, largoPlantillaCm }).success

    expect(valida('')).toBe(true)
    expect(valida('25.55')).toBe(true)
    expect(valida('100')).toBe(true)
    expect(valida('0')).toBe(false)
    expect(valida('100.01')).toBe(false)
    expect(valida('25.555')).toBe(false)
  })

  it('un código de barras de 13 dígitos debe traer bien su dígito verificador', () => {
    expect(esquemaVariante.safeParse({ ...valoresDeVariante(variante()), codigoBarras: '2000000000016' }).success).toBe(false)
  })
})

describe('agregar tallas y precio por lote', () => {
  it('agregar exige al menos una talla; sin precio, toman el precio base (null)', () => {
    expect(esquemaAgregarTallas.safeParse({ tallaIds: [], precio: '', existenciaMinima: 1 }).success).toBe(false)

    const datos = esquemaAgregarTallas.parse({ tallaIds: [41, 42], precio: '', existenciaMinima: 2 })
    expect(solicitudAgregarTallas(datos)).toEqual({ tallaIds: [41, 42], precio: null, existenciaMinima: 2, codigoBarras: null, origenCodigoBarras: null })
    expect(solicitudAgregarTallas(esquemaAgregarTallas.parse({ tallaIds: [41], precio: '480', existenciaMinima: 0 })).precio).toBe(480)
  })

  it('agregar con el mismo código para todas lo envía con su origen; mal escrito se rechaza', () => {
    const base = { tallaIds: [41, 42], precio: '', existenciaMinima: 1 }
    const deCaja = solicitudAgregarTallas(esquemaAgregarTallas.parse({ ...base, codigoBarras: ' 7501234567893 ' }))
    const generado = solicitudAgregarTallas(esquemaAgregarTallas.parse({ ...base, codigoBarras: '2000000000015', origenCodigoBarras: 'generado' }))

    expect(deCaja).toMatchObject({ codigoBarras: '7501234567893', origenCodigoBarras: 'fabricante' })
    expect(generado).toMatchObject({ codigoBarras: '2000000000015', origenCodigoBarras: 'generado' })
    expect(esquemaAgregarTallas.safeParse({ ...base, codigoBarras: '7501234567890' }).success).toBe(false)
  })

  it('el precio por lote exige tallas y un precio válido', () => {
    expect(esquemaPrecioTallas.safeParse({ varianteIds: [], precio: '450' }).success).toBe(false)
    expect(esquemaPrecioTallas.safeParse({ varianteIds: [7], precio: '' }).success).toBe(false)
    expect(solicitudPrecioTallas(esquemaPrecioTallas.parse({ varianteIds: [7, 8], precio: ' 499.99 ' }))).toEqual({ varianteIds: [7, 8], precio: 499.99 })
  })
})
