import { describe, expect, it } from 'vitest'
import { esquemaProveedor, valoresDeProveedor } from './esquemas.ts'

const vacio = valoresDeProveedor()

function errores(cambios: Partial<typeof vacio>): string[] {
  const resultado = esquemaProveedor.safeParse({ ...vacio, nombre: 'El Sol', ...cambios })
  return resultado.success ? [] : resultado.error.issues.map((i) => i.path.join('.'))
}

describe('esquemaProveedor', () => {
  it('solo el nombre es obligatorio y lo vacío se envía como null', () => {
    expect(esquemaProveedor.parse({ ...vacio, nombre: '  El Sol ', direccion: '   ' })).toEqual({
      nombre: 'El Sol',
      nit: null,
      telefono: null,
      correo: null,
      direccion: null,
    })
    expect(errores({ nombre: '  ' })).toEqual(['nombre'])
  })

  it('valida el NIT con su dígito verificador', () => {
    expect(errores({ nit: '576937-K' })).toEqual([])
    expect(errores({ nit: '576937-9' })).toEqual(['nit'])
  })

  it('el teléfono lleva exactamente 8 dígitos', () => {
    expect(errores({ telefono: '55551234' })).toEqual([])
    expect(errores({ telefono: '5555-1234' })).toEqual(['telefono'])
  })

  it.each(['ventas', 'ventas@elsol', 'ventas @elsol.com', 'ventas@elsol.'])('rechaza el correo %s', (correo) => {
    expect(errores({ correo })).toEqual(['correo'])
  })

  it('acepta un correo normal', () => {
    expect(errores({ correo: 'ventas@el-sol.com.gt' })).toEqual([])
  })
})
