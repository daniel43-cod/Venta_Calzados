import { zodResolver } from '@hookform/resolvers/zod'
import { Package } from 'lucide-react'
import { useEffect, useState } from 'react'
import { FormProvider, useForm, useFormContext } from 'react-hook-form'
import { Link, useNavigate } from 'react-router'
import { Aviso } from '../../components/ui/Aviso.tsx'
import { Boton, clasesBoton } from '../../components/ui/Boton.tsx'
import { Campo } from '../../components/ui/Campo.tsx'
import { Tarjeta } from '../../components/ui/Tarjeta.tsx'
import { mensajeDeError } from '../../lib/api.ts'
import { marcarErroresDelServidor } from '../../lib/formularios.ts'
import { notificar } from '../../lib/notificaciones.ts'
import { PRODUCTO_CODIGO_LONGITUD_MAXIMA } from '../../lib/reglas.ts'
import { useRetardado } from '../../lib/useRetardado.ts'
import { EncabezadoPagina } from '../admin/EncabezadoPagina.tsx'
import { RUTA_PRODUCTOS } from '../catalogo/SeccionCatalogo.tsx'
import { useCodigoPropuesto, useCrearProducto } from './api.ts'
import { CamposDatosProducto } from './CamposDatosProducto.tsx'
import { EleccionTallas } from './EleccionTallas.tsx'
import { esquemaNuevoProducto, type DatosNuevoProducto, type FormularioNuevoProducto } from './esquemas.ts'
import { FotoPrincipal } from './FotoPrincipal.tsx'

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
  return (
    <Tarjeta titulo="Datos del producto" icono={Package}>
      <CamposDatosProducto
        campoCodigo={<CampoCodigo />}
        ayudaPrecio="Todas las tallas empiezan con este precio; después puedes cambiar el de cada una."
      />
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

