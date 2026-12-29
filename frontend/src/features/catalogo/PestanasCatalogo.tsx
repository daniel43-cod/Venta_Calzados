import { apiCategorias, apiMarcas, apiTallas } from './api.ts'
import { crearFormularioNombre } from './FormularioNombre.tsx'
import { FormularioTalla } from './FormularioTalla.tsx'
import { ListaCatalogo } from './ListaCatalogo.tsx'
import { NOMBRES_CATEGORIA, NOMBRES_MARCA, NOMBRES_TALLA } from './nombres.ts'
import type { ElementoCatalogo } from './tipos.ts'

const EFECTO_EN_PRODUCTOS = 'ya no se podrá elegir en productos nuevos'
const EFECTO_EN_VARIANTES = 'ya no se podrá elegir en variantes nuevas'

const FormularioMarca = crearFormularioNombre({ api: apiMarcas, nombres: NOMBRES_MARCA, codigoRepetido: 'marca.nombre_repetido', ejemplo: 'Nike' })
const FormularioCategoria = crearFormularioNombre({
  api: apiCategorias,
  nombres: NOMBRES_CATEGORIA,
  codigoRepetido: 'categoria.nombre_repetido',
  ejemplo: 'Deportivo',
})

const celdaNombre = (elemento: ElementoCatalogo) => <td className="px-4 py-3 font-semibold">{elemento.nombre}</td>

export function ListaMarcas() {
  return (
    <ListaCatalogo
      api={apiMarcas}
      nombres={NOMBRES_MARCA}
      encabezados={['Marca']}
      celdas={celdaNombre}
      nombreDe={(marca) => marca.nombre}
      buscador={{ etiqueta: 'Buscar marcas', placeholder: 'Buscar por nombre' }}
      Formulario={FormularioMarca}
      efectoDesactivar={EFECTO_EN_PRODUCTOS}
    />
  )
}

export function ListaCategorias() {
  return (
    <ListaCatalogo
      api={apiCategorias}
      nombres={NOMBRES_CATEGORIA}
      encabezados={['Categoría']}
      celdas={celdaNombre}
      nombreDe={(categoria) => categoria.nombre}
      buscador={{ etiqueta: 'Buscar categorías', placeholder: 'Buscar por nombre' }}
      Formulario={FormularioCategoria}
      efectoDesactivar={EFECTO_EN_PRODUCTOS}
    />
  )
}

export function ListaTallas() {
  return (
    <ListaCatalogo
      api={apiTallas}
      nombres={NOMBRES_TALLA}
      encabezados={['Talla']}
      celdas={(talla) => <td className="px-4 py-3 font-semibold tabular-nums">{talla.numero}</td>}
      nombreDe={(talla) => String(talla.numero)}
      buscador={{ etiqueta: 'Buscar tallas', placeholder: 'Buscar por número', numerico: true }}
      Formulario={FormularioTalla}
      efectoDesactivar={EFECTO_EN_VARIANTES}
    />
  )
}
