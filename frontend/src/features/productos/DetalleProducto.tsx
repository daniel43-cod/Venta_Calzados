import { zodResolver } from '@hookform/resolvers/zod'
import { ArrowLeft, FileText, Globe, GlobeLock, ToggleLeft, ToggleRight } from 'lucide-react'
import { useState } from 'react'
import { FormProvider, useForm, useFormContext } from 'react-hook-form'
import { Link, useLocation, useParams } from 'react-router'
import { Aviso } from '../../components/ui/Aviso.tsx'
import { Boton } from '../../components/ui/Boton.tsx'
import { Campo } from '../../components/ui/Campo.tsx'
import { Cargando } from '../../components/ui/Cargando.tsx'
import { Pastilla, PastillaEstado } from '../../components/ui/Pastilla.tsx'
import { Tarjeta } from '../../components/ui/Tarjeta.tsx'
import { ErrorApi, mensajeDeError } from '../../lib/api.ts'
import { marcarErroresDelServidor } from '../../lib/formularios.ts'
import { notificar } from '../../lib/notificaciones.ts'
import { PRODUCTO_CODIGO_LONGITUD_MAXIMA } from '../../lib/reglas.ts'
import { NoEncontrada } from '../admin/NoEncontrada.tsx'
import { PestanasCatalogo, RUTA_PRODUCTOS } from '../catalogo/SeccionCatalogo.tsx'
import { tieneAlguno, usePerfil } from '../sesion/perfil.ts'
import { Permisos } from '../sesion/permisos.ts'
import { ConfirmarAccionProducto, useAccionesProducto } from './AccionesProducto.tsx'
import { accionDeEstado, accionDePublicacion, estadoDeDetalle, motivoParaNoPublicar } from './accionesProducto.ts'
import { useActualizarProducto, useProducto } from './api.ts'
import { CamposDatosProducto } from './CamposDatosProducto.tsx'
import { esquemaDatosProducto, solicitudProducto, valoresDeProducto, type DatosProducto, type FormularioDatosProducto } from './esquemas.ts'
import { FotosProducto } from './FotosProducto.tsx'
import { MiniaturaProducto } from './MiniaturaProducto.tsx'
import { filtrosParaVolver, idDeProducto } from './rutaDetalle.ts'
import { TallasProducto } from './TallasProducto.tsx'
import { textoGenero, type ProductoDetalle } from './tipos.ts'

/** El botón Guardar va en el encabezado, como en el boceto, y envía este formulario. */
const ID_FORMULARIO_DATOS = 'datos-generales-producto'
const CAMPOS_DATOS = ['nombre', 'codigo', 'marcaId', 'categoriaId', 'genero', 'descripcion', 'precioBase', 'pesoLb'] as const
const CAMPOS_POR_CODIGO = {
  'producto.codigo_repetido': 'codigo',
  'producto.marca_inexistente': 'marcaId',
  'producto.marca_inactiva': 'marcaId',
  'producto.categoria_inexistente': 'categoriaId',
  'producto.categoria_inactiva': 'categoriaId',
} as const

/**
 * Detalle de un producto, dentro de la sección Productos: datos generales, fotos y tallas. Con productos.ver se
 * consulta; todo cambio pide productos.gestionar (la API también lo impide).
 */
export function DetalleProducto() {
  const id = idDeProducto(useParams().id)
  // La clave reinicia el formulario al pasar de un producto a otro.
  return id === null ? <NoEncontrada /> : <CargaDelProducto key={id} id={id} />
}

function CargaDelProducto({ id }: { id: number }) {
  const producto = useProducto(id)

  // Si una recarga posterior falla, se sigue mostrando lo que ya había (y lo que se esté escribiendo).
  if (producto.data) return <Detalle producto={producto.data} />
  if (producto.error instanceof ErrorApi && producto.error.estado === 404) return <NoEncontrada />

  return (
    <>
      <PestanasCatalogo />
      {producto.isError ? (
        <Aviso tono="error">No se pudo cargar el producto. {mensajeDeError(producto.error)}</Aviso>
      ) : (
        <Cargando texto="Cargando producto…" />
      )}
    </>
  )
}

function Detalle({ producto }: { producto: ProductoDetalle }) {
  const puedeGestionar = tieneAlguno(usePerfil(), [Permisos.ProductosGestionar])
  const edicion = useEdicionDatos(producto)

  return (
    <>
      <PestanasCatalogo />
      <EncabezadoProducto producto={producto} puedeGestionar={puedeGestionar} guardando={edicion.formulario.formState.isSubmitting} />
      <div className="grid items-start gap-5 xl:grid-cols-[360px_minmax(0,1fr)]">
        <div className="flex min-w-0 flex-col gap-5">
          <Tarjeta titulo="Datos generales" icono={FileText}>
            <FormProvider {...edicion.formulario}>
              <form id={ID_FORMULARIO_DATOS} onSubmit={edicion.enviar} noValidate>
                {/* Sin permiso para gestionar, los campos solo se leen. */}
                <fieldset disabled={!puedeGestionar} className="flex min-w-0 flex-col gap-4">
                  {edicion.errorGeneral && <Aviso tono="error">{edicion.errorGeneral}</Aviso>}
                  <CamposDatosProducto
                    campoCodigo={<CampoCodigo />}
                    ayudaPrecio="Se propone a las tallas que agregues. El precio de cada talla se cambia en la tabla."
                    actuales={{ marca: producto.marca, categoria: producto.categoria }}
                  />
                </fieldset>
              </form>
            </FormProvider>
          </Tarjeta>
          <FotosProducto producto={producto} puedeGestionar={puedeGestionar} />
        </div>
        <TallasProducto producto={producto} puedeGestionar={puedeGestionar} />
      </div>
    </>
  )
}

/** Formulario de los datos generales. Al guardar se vuelve a llenar con lo que respondió la API (ya normalizado). */
function useEdicionDatos(producto: ProductoDetalle) {
  const actualizar = useActualizarProducto(producto.id)
  const [errorGeneral, setErrorGeneral] = useState<string | null>(null)
  const formulario = useForm<FormularioDatosProducto, unknown, DatosProducto>({
    resolver: zodResolver(esquemaDatosProducto),
    defaultValues: valoresDeProducto(producto),
  })

  const enviar = formulario.handleSubmit(async (datos) => {
    setErrorGeneral(null)
    try {
      const guardado = await actualizar.mutateAsync(solicitudProducto(datos))
      formulario.reset(valoresDeProducto(guardado))
      notificar('Datos del producto guardados.')
    } catch (error) {
      if (!marcarErroresDelServidor(error, formulario.setError, { campos: CAMPOS_DATOS, camposPorCodigo: CAMPOS_POR_CODIGO })) {
        setErrorGeneral(mensajeDeError(error))
      }
    }
  })

  return { formulario, enviar, errorGeneral }
}

/** Al editar, el código se escribe a mano. Los SKU de las tallas que ya existen no cambian (decisión del dueño). */
function CampoCodigo() {
  const {
    register,
    formState: { errors },
  } = useFormContext<FormularioDatosProducto, unknown, DatosProducto>()

  return (
    <Campo
      etiqueta="Código"
      autoComplete="off"
      autoCapitalize="characters"
      spellCheck={false}
      maxLength={PRODUCTO_CODIGO_LONGITUD_MAXIMA}
      ayuda="Cambiarlo no cambia el SKU de las tallas que ya existen."
      error={errors.codigo?.message}
      {...register('codigo')}
    />
  )
}

type PropsEncabezado = { producto: ProductoDetalle; puedeGestionar: boolean; guardando: boolean }

/** Foto, nombre y estado del producto, con publicar, activar o desactivar y Guardar, como en el boceto. */
function EncabezadoProducto({ producto, puedeGestionar, guardando }: PropsEncabezado) {
  const filtros = filtrosParaVolver(useLocation().state)
  const acciones = useAccionesProducto()
  const estado = estadoDeDetalle(producto)
  const publicacion = accionDePublicacion(estado)
  const activacion = accionDeEstado(estado)
  const motivo = motivoParaNoPublicar(estado)
  const principal = producto.imagenes.find((imagen) => imagen.esPrincipal)

  return (
    <div className="mb-5 flex flex-col gap-3">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div className="flex min-w-0 items-center gap-3.5">
          <MiniaturaProducto url={principal?.miniaturaUrl ?? null} tamano="encabezado" />
          <div className="min-w-0">
            <Link
              to={`${RUTA_PRODUCTOS}${filtros}`}
              className="inline-flex min-h-11 items-center gap-1 text-[13px] font-semibold text-dorado-oscuro no-underline hover:text-cafe sm:min-h-7"
            >
              <ArrowLeft aria-hidden="true" className="size-4" />
              Volver a productos
            </Link>
            <div className="flex flex-wrap items-center gap-x-2.5 gap-y-1">
              <h1 className="font-serif text-[30px] leading-tight font-semibold">{producto.nombre}</h1>
              <span className="rounded-full bg-crema px-2.5 py-0.5 text-xs font-semibold whitespace-nowrap text-cafe">
                {producto.categoria.nombre} · {textoGenero(producto.genero)}
              </span>
            </div>
            <p className="text-[13px] text-gris">
              <span className="font-mono tracking-wide">{producto.codigo}</span> · {producto.marca.nombre}
            </p>
          </div>
        </div>
        <div className="flex flex-wrap items-center gap-2.5">
          <Pastilla tono={producto.publicado ? 'dorado' : 'neutro'}>{producto.publicado ? 'Publicado' : 'No publicado'}</Pastilla>
          {!producto.activo && <PastillaEstado activo={false} />}
          {puedeGestionar && (
            <>
              <Boton
                variante="fantasma"
                icono={activacion === 'desactivar' ? <ToggleRight aria-hidden="true" className="size-4.5" /> : <ToggleLeft aria-hidden="true" className="size-4.5" />}
                disabled={acciones.procesando}
                requiereConexion
                onClick={() => acciones.pedir({ accion: activacion, producto: estado })}
              >
                {activacion === 'desactivar' ? 'Desactivar' : 'Activar'}
              </Boton>
              <Boton
                variante="secundario"
                icono={publicacion === 'publicar' ? <Globe aria-hidden="true" className="size-4.5" /> : <GlobeLock aria-hidden="true" className="size-4.5" />}
                disabled={motivo !== null || acciones.procesando}
                aria-describedby={motivo ? 'motivo-sin-publicar' : undefined}
                requiereConexion
                onClick={() => acciones.pedir({ accion: publicacion, producto: estado })}
              >
                {publicacion === 'publicar' ? 'Publicar en la tienda' : 'Quitar de la tienda'}
              </Boton>
              <Boton type="submit" form={ID_FORMULARIO_DATOS} cargando={guardando} requiereConexion>
                Guardar
              </Boton>
            </>
          )}
        </div>
      </div>
      {puedeGestionar && motivo && (
        <p id="motivo-sin-publicar" className="text-right text-xs text-gris">
          Para publicarlo en la tienda en línea, {motivo}.
        </p>
      )}
      {acciones.errorDirecto && <Aviso tono="error">{acciones.errorDirecto}</Aviso>}
      {puedeGestionar && <ConfirmarAccionProducto {...acciones.confirmacion} procesando={acciones.procesando} />}
    </div>
  )
}
