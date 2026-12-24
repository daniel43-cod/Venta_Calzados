import { describe, expect, it } from 'vitest'
import { esquemaRestablecerContrasena, esquemaRol, esquemaUsuario } from './esquemas.ts'

const validos = { nombre: 'Ana', apellido: 'López', telefono: '42223333', nombreUsuario: 'ana.lopez', rolId: 3 }

function erroresDe(resultado: { success: boolean; error?: { issues: { path: PropertyKey[] }[] } }): string[] {
  return resultado.success ? [] : (resultado.error?.issues.map((i) => String(i.path[0])) ?? [])
}

describe('esquemaUsuario (mismas reglas que ReglasUsuario.cs)', () => {
  it('al crear exige la contraseña de al menos 8 caracteres', () => {
    expect(erroresDe(esquemaUsuario('crear').safeParse({ ...validos, contrasena: 'corta' }))).toEqual(['contrasena'])
    expect(esquemaUsuario('crear').safeParse({ ...validos, contrasena: 'suficiente' }).success).toBe(true)
  })

  it('al crear muestra el error de la contraseña junto con los demás', () => {
    const errores = erroresDe(esquemaUsuario('crear').safeParse({ ...validos, nombre: '', contrasena: '' }))
    expect(errores).toEqual(expect.arrayContaining(['nombre', 'contrasena']))
  })

  it('al editar no pide contraseña', () => {
    expect(esquemaUsuario('editar').safeParse(validos).success).toBe(true)
  })

  it.each(['4222333', '422233334', '4222-333', '4222 3333', 'abcdefgh', '４２２２３３３３'])('rechaza el teléfono "%s"', (telefono) => {
    expect(erroresDe(esquemaUsuario('editar').safeParse({ ...validos, telefono }))).toEqual(['telefono'])
  })

  it('normaliza el nombre de usuario: sin espacios a los lados y en minúsculas', () => {
    const resultado = esquemaUsuario('editar').parse({ ...validos, nombreUsuario: '  Ana.Lopez ' })
    expect(resultado.nombreUsuario).toBe('ana.lopez')
  })

  it.each(['an', 'ana lopez', 'añoro', 'josé', 'a'.repeat(31), 'ana-lopez'])('rechaza el nombre de usuario "%s"', (nombreUsuario) => {
    expect(erroresDe(esquemaUsuario('editar').safeParse({ ...validos, nombreUsuario }))).toEqual(['nombreUsuario'])
  })

  it('exige elegir un rol', () => {
    expect(erroresDe(esquemaUsuario('editar').safeParse({ ...validos, rolId: undefined }))).toEqual(['rolId'])
  })

  it('el nombre no puede quedar en blanco ni pasar de 100 caracteres', () => {
    expect(erroresDe(esquemaUsuario('editar').safeParse({ ...validos, nombre: '   ' }))).toEqual(['nombre'])
    expect(erroresDe(esquemaUsuario('editar').safeParse({ ...validos, nombre: 'a'.repeat(101) }))).toEqual(['nombre'])
  })
})

describe('esquemaRestablecerContrasena', () => {
  it('exige que la confirmación coincida', () => {
    expect(erroresDe(esquemaRestablecerContrasena.safeParse({ contrasenaNueva: 'contrasena-1', confirmacion: 'contrasena-2' }))).toEqual([
      'confirmacion',
    ])
  })
})

describe('esquemaRol (mismas reglas que Roles/Validadores.cs)', () => {
  it('la descripción es opcional y el nombre llega hasta 50 caracteres', () => {
    expect(esquemaRol.safeParse({ nombre: 'Cajero', descripcion: '', permisos: [] }).success).toBe(true)
    expect(erroresDe(esquemaRol.safeParse({ nombre: 'a'.repeat(51), descripcion: '', permisos: [] }))).toEqual(['nombre'])
  })
})
