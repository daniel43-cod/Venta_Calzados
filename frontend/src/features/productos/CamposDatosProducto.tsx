import type { ReactNode } from 'react'
import { useFormContext } from 'react-hook-form'
import { AreaTexto } from '../../components/ui/AreaTexto.tsx'
import { Aviso } from '../../components/ui/Aviso.tsx'
import { Campo } from '../../components/ui/Campo.tsx'
import { CampoSeleccion } from '../../components/ui/CampoSeleccion.tsx'
import { mensajeDeError } from '../../lib/api.ts'
import { PRODUCTO_DESCRIPCION_LONGITUD_MAXIMA, PRODUCTO_NOMBRE_LONGITUD_MAXIMA } from '../../lib/reglas.ts'
import { apiCategorias, apiMarcas } from '../catalogo/api.ts'
import type { ElementoCatalogo } from '../catalogo/tipos.ts'
import type { DatosProducto, FormularioDatosProducto } from './esquemas.ts'
import { GENEROS, type Referencia } from './tipos.ts'

type Props = {
  /** Al crear, el sistema propone el código mientras se escribe el nombre; al editar se escribe a mano. */
  campoCodigo: ReactNode
  ayudaPrecio: string
  /** Al editar: la marca y la categoría que ya tiene se pueden conservar aunque estén desactivadas (regla del dominio). */
  actuales?: { marca: Referencia; categoria: Referencia }
}

/** Vacío en una lista desplegable es "sin elegir" (el esquema dice qué falta). */
const idElegido = (valor: string) => (valor === '' ? undefined : Number(valor))

/**
 * Nombre, código, marca, categoría, género, precio base, peso y descripción, iguales al crear y al editar.
 * Se acomodan al ancho de su tarjeta (consultas de contenedor), no al de la pantalla.
 */
export function CamposDatosProducto({ campoCodigo, ayudaPrecio, actuales }: Props) {
  const {
    register,
    formState: { errors },
  } = useFormContext<FormularioDatosProducto, unknown, DatosProducto>()
  const marcas = apiMarcas.useParaElegir('activos')
  const categorias = apiCategorias.useParaElegir('activos')

  return (
    <div className="@container flex flex-col gap-4">
      {(marcas.isError || categorias.isError) && (
        <Aviso tono="error">No se pudieron cargar las marcas o las categorías. {mensajeDeError(marcas.error ?? categorias.error)}</Aviso>
      )}
      <div className="grid gap-4 @md:grid-cols-[minmax(0,1fr)_160px]">
        <Campo
          etiqueta="Nombre"
          autoComplete="off"
          maxLength={PRODUCTO_NOMBRE_LONGITUD_MAXIMA}
          placeholder="Ej.: Runner Xtreme"
          error={errors.nombre?.message}
          {...register('nombre')}
        />
        {campoCodigo}
      </div>
      <div className="grid grid-cols-2 gap-4 @xl:grid-cols-3">
        <CampoSeleccion
          etiqueta="Marca"
          disabled={marcas.isPending}
          error={errors.marcaId?.message}
          {...register('marcaId', { setValueAs: idElegido })}
        >
          <option value="">{marcas.isPending ? 'Cargando…' : 'Elige una marca'}</option>
          <OpcionesElegibles elementos={marcas.data} actual={actuales?.marca} />
        </CampoSeleccion>
        <CampoSeleccion
          etiqueta="Categoría"
          disabled={categorias.isPending}
          error={errors.categoriaId?.message}
          {...register('categoriaId', { setValueAs: idElegido })}
        >
          <option value="">{categorias.isPending ? 'Cargando…' : 'Elige una categoría'}</option>
          <OpcionesElegibles elementos={categorias.data} actual={actuales?.categoria} />
        </CampoSeleccion>
        <CampoSeleccion
          etiqueta="Género"
          error={errors.genero?.message}
          {...register('genero', { setValueAs: (valor: string) => (valor === '' ? undefined : valor) })}
        >
          <option value="">Elige el género</option>
          {GENEROS.map((genero) => (
            <option key={genero.valor} value={genero.valor}>
              {genero.texto}
            </option>
          ))}
        </CampoSeleccion>
      </div>
      <div className="grid gap-4 @md:grid-cols-2">
        <Campo
          etiqueta="Precio base (Q)"
          inputMode="decimal"
          autoComplete="off"
          placeholder="0.00"
          ayuda={ayudaPrecio}
          error={errors.precioBase?.message}
          {...register('precioBase')}
        />
        <Campo
          etiqueta="Peso en libras (opcional)"
          inputMode="decimal"
          autoComplete="off"
          placeholder="Ej.: 1.5"
          error={errors.pesoLb?.message}
          {...register('pesoLb')}
        />
      </div>
      <AreaTexto
        etiqueta="Descripción (opcional)"
        maxLength={PRODUCTO_DESCRIPCION_LONGITUD_MAXIMA}
        error={errors.descripcion?.message}
        {...register('descripcion')}
      />
    </div>
  )
}

type PropsOpciones = { elementos?: ElementoCatalogo[]; actual?: Referencia }

/**
 * Las activas y, al editar, la que ya tiene el producto (marcas y categorías, en femenino). La actual se muestra
 * desde el principio, aunque la lista no haya cargado, para que la lista desplegable la tenga elegida; si la lista
 * cargó y no la trae, es porque está desactivada.
 */
function OpcionesElegibles({ elementos, actual }: PropsOpciones) {
  const activas = elementos ?? []
  const conservada = actual && !activas.some((e) => e.id === actual.id) ? [{ ...actual, activo: elementos === undefined }] : []
  return [...activas, ...conservada].map((elemento) => (
    <option key={elemento.id} value={elemento.id}>
      {elemento.activo ? elemento.nombre : `${elemento.nombre} (inactiva)`}
    </option>
  ))
}
