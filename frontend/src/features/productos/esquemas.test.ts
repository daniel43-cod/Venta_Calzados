import { describe, expect, it } from 'vitest'
import { IMAGEN_BYTES_MAXIMOS } from '../../lib/reglas.ts'
import { esquemaNuevoProducto, formularioNuevoProducto, montoValido, problemaDeImagen } from './esquemas.ts'

// Mismas reglas que Application/Catalogo/Productos/Validadores.cs.

function foto(tipo = 'image/png', bytes = 1024, nombre = 'foto.png'): File {
  return new File([new Uint8Array(bytes)], nombre, { type: tipo })
}

const valido = {
  nombre: '  Runner Xtreme ',
  codigo: ' rx ',
  marcaId: 1,
  categoriaId: 2,
  genero: 'unisex',
  descripcion: '',
  precioBase: '450.50',
  pesoLb: '',
  tallas: [
    { tallaId: 10, existenciaMinima: 1 },
    { tallaId: 11, existenciaMinima: 3 },
  ],
  imagen: foto(),
}

function errores(datos: Record<string, unknown>): string[] {
  const resultado = esquemaNuevoProducto.safeParse(datos)
  return resultado.success ? [] : resultado.error.issues.map((i) => i.path.join('.'))
}

describe('esquemaNuevoProducto', () => {
  it('limpia espacios y pasa el código a mayúsculas, como lo guarda la API', () => {
    const datos = esquemaNuevoProducto.parse(valido)

    expect(datos.nombre).toBe('Runner Xtreme')
    expect(datos.codigo).toBe('RX')
    expect(datos.precioBase).toBe('450.50')
  })

  it.each(['R', 'RUNNERXTREME', 'R X', 'R-X', 'ÑA'])('rechaza el código "%s"', (codigo) => {
    expect(errores({ ...valido, codigo })).toEqual(['codigo'])
  })

  it('exige marca, categoría y género', () => {
    expect(errores({ ...valido, marcaId: Number.NaN, categoriaId: 0, genero: '' })).toEqual(['marcaId', 'categoriaId', 'genero'])
  })

  it.each(['0', '-5', '12.345', '12,50', 'abc', ''])('rechaza el precio "%s"', (precioBase) => {
    expect(errores({ ...valido, precioBase })).toEqual(['precioBase'])
  })

  it('el peso es opcional, y si se escribe va de 0.01 a 99.99 lb', () => {
    expect(errores({ ...valido, pesoLb: '1.25' })).toEqual([])
    expect(errores({ ...valido, pesoLb: '100' })).toEqual(['pesoLb'])
    expect(errores({ ...valido, pesoLb: '0' })).toEqual(['pesoLb'])
  })

  it('exige al menos una talla y cada talla una sola vez', () => {
    expect(errores({ ...valido, tallas: [] })).toEqual(['tallas'])
    expect(errores({ ...valido, tallas: [valido.tallas[0], { tallaId: 10, existenciaMinima: 5 }] })).toEqual(['tallas'])
  })

  it.each([-1, 10_001, 1.5, Number.NaN])('rechaza la existencia mínima %d en su talla', (existenciaMinima) => {
    expect(errores({ ...valido, tallas: [valido.tallas[0], { tallaId: 11, existenciaMinima }] })).toEqual([
      'tallas.1.existenciaMinima',
    ])
  })

  it('acepta una existencia mínima de 0 (sin aviso)', () => {
    expect(errores({ ...valido, tallas: [{ tallaId: 10, existenciaMinima: 0 }] })).toEqual([])
  })

  it('el código de fábrica es opcional; si viene, se limpia y debe ser válido en su talla', () => {
    const datos = esquemaNuevoProducto.parse({ ...valido, tallas: [{ tallaId: 10, existenciaMinima: 1, codigoBarras: ' 7501234567893 ' }] })

    expect(datos.tallas[0].codigoBarras).toBe('7501234567893')
    expect(esquemaNuevoProducto.parse(valido).tallas[1].codigoBarras).toBe('')
    expect(datos.tallas[0].origenCodigoBarras).toBe('fabricante')
    expect(errores({ ...valido, tallas: [{ tallaId: 10, existenciaMinima: 1, codigoBarras: '7501234567890' }] })).toEqual([
      'tallas.0.codigoBarras',
    ])
  })

  it('un código de fábrica no se repite en dos tallas; las vacías no cuentan', () => {
    const conCodigo = (tallaId: number, codigoBarras: string) => ({ tallaId, existenciaMinima: 1, codigoBarras })

    expect(errores({ ...valido, tallas: [conCodigo(10, '7501234567893'), conCodigo(11, '7501234567893')] })).toEqual(['tallas.1.codigoBarras'])
    expect(errores({ ...valido, tallas: [conCodigo(10, ''), conCodigo(11, ''), conCodigo(12, '12345678')] })).toEqual([])
  })

  it('exige la foto principal', () => {
    const resultado = esquemaNuevoProducto.safeParse({ ...valido, imagen: null })

    expect(resultado.error?.issues[0]?.message).toBe('Elige la foto principal.')
  })
})

describe('montoValido', () => {
  it.each([
    ['450', true],
    ['450.5', true],
    ['0.01', true],
    ['9999999999.99', true],
    ['10000000000', false],
    ['.5', false],
    ['450.', false],
  ])('"%s" → %s', (monto, esperado) => {
    expect(montoValido(monto, 9_999_999_999.99)).toBe(esperado)
  })
})

describe('problemaDeImagen', () => {
  it.each(['image/jpeg', 'image/png', 'image/webp'])('acepta %s', (tipo) => {
    expect(problemaDeImagen(foto(tipo))).toBeNull()
  })

  it.each(['image/gif', 'image/heic', 'application/pdf', ''])('rechaza el tipo "%s"', (tipo) => {
    expect(problemaDeImagen(foto(tipo))).toBe('Solo se aceptan fotos JPEG, PNG o WebP.')
  })

  it('rechaza un archivo vacío o de más de 10 MB', () => {
    expect(problemaDeImagen(foto('image/png', 0))).toBe('El archivo está vacío.')
    expect(problemaDeImagen(foto('image/png', IMAGEN_BYTES_MAXIMOS))).toBeNull()
    expect(problemaDeImagen(foto('image/png', IMAGEN_BYTES_MAXIMOS + 1))).toBe('La foto pesa más de 10 MB.')
  })
})

describe('formularioNuevoProducto', () => {
  it('arma el multipart con las tallas por índice y la foto', () => {
    const tallas = [valido.tallas[0], { ...valido.tallas[1], codigoBarras: '2000000000015', origenCodigoBarras: 'generado' }]
    const formulario = formularioNuevoProducto(esquemaNuevoProducto.parse({ ...valido, pesoLb: '1.25', tallas }))

    expect(formulario.get('nombre')).toBe('Runner Xtreme')
    expect(formulario.get('codigo')).toBe('RX')
    expect(formulario.get('marcaId')).toBe('1')
    expect(formulario.get('genero')).toBe('unisex')
    expect(formulario.get('precioBase')).toBe('450.50')
    expect(formulario.get('pesoLb')).toBe('1.25')
    expect(formulario.get('tallas[0].tallaId')).toBe('10')
    expect(formulario.get('tallas[1].existenciaMinima')).toBe('3')
    expect(formulario.has('tallas[0].codigoBarras')).toBe(false)
    expect(formulario.get('tallas[1].codigoBarras')).toBe('2000000000015')
    expect(formulario.get('tallas[1].origenCodigoBarras')).toBe('generado')
    expect(formulario.has('tallas[0].origenCodigoBarras')).toBe(false)
    expect((formulario.get('imagen') as File).name).toBe('foto.png')
  })

  it('no envía lo opcional vacío', () => {
    const formulario = formularioNuevoProducto(esquemaNuevoProducto.parse(valido))

    expect(formulario.has('descripcion')).toBe(false)
    expect(formulario.has('pesoLb')).toBe(false)
    expect(formulario.has('tallas[0].codigoBarras')).toBe(false)
  })
})
