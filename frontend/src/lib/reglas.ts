/** Reglas compartidas con la API (Zapateria.Domain). Si cambian allá, cambian aquí. */
export const CONTRASENA_LONGITUD_MINIMA = 8
export const CONTRASENA_LONGITUD_MAXIMA = 128
export const NOMBRE_USUARIO_LONGITUD_MAXIMA = 30

export const ZONA_HORARIA = 'America/Guatemala'

export const NOMBRE_PERSONA_LONGITUD_MAXIMA = 100
export const NOMBRE_USUARIO_LONGITUD_MINIMA = 3
/** Igual que Domain.Common.NombreUsuario.PatronSql: letras sin tildes, números, punto o guion bajo. */
export const PATRON_NOMBRE_USUARIO = /^[a-z0-9._]{3,30}$/
export const TELEFONO_LONGITUD = 8
/** Todo teléfono del sistema: exactamente 8 dígitos, solo números. */
export const PATRON_TELEFONO = /^[0-9]{8}$/

export const ROL_NOMBRE_LONGITUD_MAXIMA = 50
export const ROL_DESCRIPCION_LONGITUD_MAXIMA = 250

export const BUSQUEDA_LONGITUD_MAXIMA = 100
export const TAMANO_PAGINA = 20

// Catálogo (Zapateria.Domain/Catalogo)
export const CATALOGO_NOMBRE_LONGITUD_MAXIMA = 60
export const TALLA_MINIMA = 1
export const TALLA_MAXIMA = 60
/** Las tallas son pocas: se piden todas en una página (el máximo que acepta la API). */
export const TAMANO_PAGINA_MAXIMO = 100
