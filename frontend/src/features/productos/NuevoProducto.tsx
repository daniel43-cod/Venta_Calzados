import { zodResolver } from '@hookform/resolvers/zod'
import { Package } from 'lucide-react'
import { useEffect, useState } from 'react'
import { FormProvider, useForm, useFormContext } from 'react-hook-form'
import { Link, useNavigate } from 'react-router'
import { AreaTexto } from '../../components/ui/AreaTexto.tsx'
import { Aviso } from '../../components/ui/Aviso.tsx'
import { Boton, clasesBoton } from '../../components/ui/Boton.tsx'
import { Campo } from '../../components/ui/Campo.tsx'
import { CampoSeleccion } from '../../components/ui/CampoSeleccion.tsx'
import { Tarjeta } from '../../components/ui/Tarjeta.tsx'
import { mensajeDeError } from '../../lib/api.ts'
import { marcarErroresDelServidor } from '../../lib/formularios.ts'
import { notificar } from '../../lib/notificaciones.ts'
import { PRODUCTO_CODIGO_LONGITUD_MAXIMA, PRODUCTO_DESCRIPCION_LONGITUD_MAXIMA, PRODUCTO_NOMBRE_LONGITUD_MAXIMA } from '../../lib/reglas.ts'
import { useRetardado } from '../../lib/useRetardado.ts'
import { EncabezadoPagina } from '../admin/EncabezadoPagina.tsx'
import { apiCategorias, apiMarcas } from '../catalogo/api.ts'
import { RUTA_PRODUCTOS } from '../catalogo/SeccionCatalogo.tsx'
import type { ElementoCatalogo } from '../catalogo/tipos.ts'
import { useCodigoPropuesto, useCrearProducto } from './api.ts'
import { EleccionTallas } from './EleccionTallas.tsx'
import { esquemaNuevoProducto, type DatosNuevoProducto, type FormularioNuevoProducto } from './esquemas.ts'
import { FotoPrincipal } from './FotoPrincipal.tsx'
import { GENEROS } from './tipos.ts'

const CAMPOS = ['nombre', 'codigo', 'marcaId', 'categoriaId', 'genero', 'descripcion', 'precioBase', 'pesoLb', 'tallas', 'imagen'] as const
const CAMPOS_POR_CODIGO = {
  'producto.codigo_repetido': 'codigo',
  'variante.sku_repetido': 'codigo',
  'producto.marca_inexistente': 'marcaId',
  'producto.marca_inactiva': 'marcaId',
  'producto.categoria_inexistente': 'categoriaId',
  'producto.categoria_inactiva': 'categoriaId',
  'variante.talla_inexistente': 'tallas',
  'variante.talla_inactiva': 'tallas',
  'variante.repetida': 'tallas',
  'variante.codigo_barras_repetido': 'tallas',
  'imagen.vacia': 'imagen',
  'imagen.muy_pesada': 'imagen',
  'imagen.formato_no_permitido': 'imagen',
  'imagen.danada': 'imagen',
  'imagen.demasiados_pixeles': 'imagen',
} as const

const VALORES_INICIALES: Partial<FormularioNuevoProducto> = {
  nombre: '',
  codigo: '',
  descripcion: '',
  precioBase: '',
  pesoLb: '',
  tallas: [],
  imagen: null,
}

/** Vacío en una lista desplegable es "sin elegir" (el esquema dice qué falta). */
const idElegido = (valor: string) => (valor === '' ? undefined : Number(valor))

/**
 * Página para crear un producto completo: datos, tallas con su existencia mínima y foto principal.
 * Se crea sin publicar; al guardarlo vuelve a la lista con un aviso.
 */
export function NuevoProducto() {
  const navegar = useNavigate()
  const crear = useCrearProducto()
  const [errorGeneral, setErrorGeneral] = useState<string | null>(null)
  const formulario = useForm<FormularioNuevoProducto, unknown, DatosNuevoProducto>({
    resolver: zodResolver(esquemaNuevoProducto),
    defaultValues: VALORES_INICIALES,
  })

  const enviar = formulario.handleSubmit(async (datos) => {
    setErrorGeneral(null)
    try {
      const creado = await crear.mutateAsync(datos)
      notificar(`Producto ${creado.nombre} creado. Queda sin publicar en la tienda en línea.`)
      navegar(RUTA_PRODUCTOS)
    } catch (error) {
      if (!marcarErroresDelServidor(error, formulario.setError, { campos: CAMPOS, camposPorCodigo: CAMPOS_POR_CODIGO })) {
        setErrorGeneral(mensajeDeError(error))
      }
    }
  })

  return (
    <>
      <EncabezadoPagina titulo="Nuevo producto" />
      <FormProvider {...formulario}>
        <form onSubmit={enviar} noValidate className="flex flex-col gap-5">
          {errorGeneral && <Aviso tono="error">{errorGeneral}</Aviso>}
          <div className="grid items-start gap-5 lg:grid-cols-[minmax(0,1fr)_320px]">
            <div className="flex min-w-0 flex-col gap-5">
              <DatosDelProducto />
              <EleccionTallas />
            </div>
            <FotoPrincipal />
          </div>
          <div className="flex flex-wrap justify-end gap-3">
            <Link to={RUTA_PRODUCTOS} className={clasesBoton('fantasma')}>
              Cancelar
            </Link>
            <Boton type="submit" cargando={formulario.formState.isSubmitting} requiereConexion>
              Guardar producto
            </Boton>
          </div>
        </form>
      </FormProvider>
    </>
  )
}

function DatosDelProducto() {
  const {
    register,
    formState: { errors },
  } = useFormContext<FormularioNuevoProducto, unknown, DatosNuevoProducto>()
  const marcas = apiMarcas.useParaElegir('activos')
  const categorias = apiCategorias.useParaElegir('activos')

  return (
    <Tarjeta titulo="Datos del producto" icono={Package}>
      <div className="flex flex-col gap-4">
        {(marcas.isError || categorias.isError) && (
          <Aviso tono="error">No se pudieron cargar las marcas o las categorías. {mensajeDeError(marcas.error ?? categorias.error)}</Aviso>
        )}
        <div className="grid gap-4 sm:grid-cols-[minmax(0,1fr)_180px]">
          <Campo
            etiqueta="Nombre"
            autoComplete="off"
            maxLength={PRODUCTO_NOMBRE_LONGITUD_MAXIMA}
            placeholder="Ej.: Runner Xtreme"
            error={errors.nombre?.message}
            {...register('nombre')}
          />
          <CampoCodigo />
        </div>
        <div className="grid gap-4 sm:grid-cols-3">
          <CampoSeleccion
            etiqueta="Marca"
            disabled={marcas.isPending}
            error={errors.marcaId?.message}
            {...register('marcaId', { setValueAs: idElegido })}
          >
            <option value="">{marcas.isPending ? 'Cargando…' : 'Elige una marca'}</option>
            <OpcionesActivas elementos={marcas.data} />
          </CampoSeleccion>
          <CampoSeleccion
            etiqueta="Categoría"
            disabled={categorias.isPending}
            error={errors.categoriaId?.message}
            {...register('categoriaId', { setValueAs: idElegido })}
          >
            <option value="">{categorias.isPending ? 'Cargando…' : 'Elige una categoría'}</option>
            <OpcionesActivas elementos={categorias.data} />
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
        <div className="grid gap-4 sm:grid-cols-2">
          <Campo
            etiqueta="Precio base (Q)"
            inputMode="decimal"
            autoComplete="off"
            placeholder="0.00"
            ayuda="Todas las tallas empiezan con este precio; después puedes cambiar el de cada una."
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
    </Tarjeta>
  )
}

/**
 * Código del producto: el sistema lo propone con las iniciales del nombre mientras se escribe.
 * Si la persona lo cambia, se respeta; si lo borra, se vuelve a proponer.
 */
function CampoCodigo() {
  const {
    register,
    setValue,
    watch,
    formState: { errors },
  } = useFormContext<FormularioNuevoProducto, unknown, DatosNuevoProducto>()
  const [editado, setEditado] = useState(false)
  const nombre = useRetardado(watch('nombre'))
  const propuesto = useCodigoPropuesto(editado ? '' : nombre)
  const codigo = watch('codigo').trim().toUpperCase()

  useEffect(() => {
    if (editado) return
    if (nombre.trim() === '') setValue('codigo', '')
    else if (propuesto.data) setValue('codigo', propuesto.data.codigo ?? '')
  }, [editado, nombre, propuesto.data, setValue])

  return (
    <Campo
      etiqueta="Código"
      autoComplete="off"
      autoCapitalize="characters"
      spellCheck={false}
      maxLength={PRODUCTO_CODIGO_LONGITUD_MAXIMA}
      ayuda={propuesto.isFetching ? 'Buscando un código libre…' : `Los SKU quedan como ${codigo || 'RX'}-40.`}
      error={errors.codigo?.message}
      {...register('codigo', { onChange: (e: { target: { value: string } }) => setEditado(e.target.value.trim() !== '') })}
    />
  )
}

/** Solo las activas: un producto nuevo no puede llevar una marca o categoría desactivada. */
function OpcionesActivas({ elementos = [] }: { elementos?: ElementoCatalogo[] }) {
  return elementos.map((elemento) => (
    <option key={elemento.id} value={elemento.id}>
      {elemento.nombre}
    </option>
  ))
}
