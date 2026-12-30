import { zodResolver } from '@hookform/resolvers/zod'
import { useState } from 'react'
import { useController, useForm } from 'react-hook-form'
import { Aviso } from '../../components/ui/Aviso.tsx'
import { Boton } from '../../components/ui/Boton.tsx'
import { Campo } from '../../components/ui/Campo.tsx'
import { Cargando } from '../../components/ui/Cargando.tsx'
import { Dialogo, PieDialogo } from '../../components/ui/Dialogo.tsx'
import { mensajeDeError } from '../../lib/api.ts'
import { quetzales } from '../../lib/dinero.ts'
import { marcarErroresDelServidor } from '../../lib/formularios.ts'
import { notificar } from '../../lib/notificaciones.ts'
import { EXISTENCIA_MINIMA_INICIAL, EXISTENCIA_MINIMA_MAXIMA } from '../../lib/reglas.ts'
import { apiTallas } from '../catalogo/api.ts'
import { CampoCodigoBarras } from './CampoCodigoBarras.tsx'
import { CodigosDelProducto } from './CodigosDelProducto.tsx'
import { useAgregarVariantes, useCambiarPrecioVariantes } from './api.ts'
import {
  esquemaAgregarTallas,
  esquemaPrecioTallas,
  solicitudAgregarTallas,
  solicitudPrecioTallas,
  type DatosAgregarTallas,
  type DatosPrecioTallas,
  type FormularioAgregarTallas,
  type FormularioPrecioTallas,
} from './esquemas.ts'
import { SeleccionTallas, type OpcionTalla } from './SeleccionTallas.tsx'
import type { ProductoDetalle } from './tipos.ts'
import { codigosDelProducto, variantesOrdenadas } from './variantes.ts'

type Props = { producto: ProductoDetalle; abierto: boolean; alCerrar: () => void }

const plural = (cantidad: number) => (cantidad === 1 ? '1 talla' : `${cantidad} tallas`)

/**
 * Agregar tallas a un producto que ya existe. Cada una recibe su SKU (RX-40) y, si no se escribe un código
 * para todas (el de su caja o uno generado), un código de barras generado distinto.
 */
export function DialogoAgregarTallas({ producto, abierto, alCerrar }: Props) {
  return (
    <Dialogo
      abierto={abierto}
      alCerrar={alCerrar}
      titulo="Agregar tallas"
      descripcion="Cada talla nueva recibe su SKU. Si dejas vacío el código de barras, el sistema genera uno para cada una; todo se puede cambiar después en su fila."
      ancho="amplio"
    >
      <ContenidoAgregar producto={producto} alTerminar={alCerrar} />
    </Dialogo>
  )
}

function ContenidoAgregar({ producto, alTerminar }: { producto: ProductoDetalle; alTerminar: () => void }) {
  const tallas = apiTallas.useParaElegir('activos')
  const agregar = useAgregarVariantes(producto.id)
  const [errorGeneral, setErrorGeneral] = useState<string | null>(null)
  const { control, register, handleSubmit, setError, setValue, clearErrors, watch, formState } = useForm<
    FormularioAgregarTallas,
    unknown,
    DatosAgregarTallas
  >({
    resolver: zodResolver(esquemaAgregarTallas),
    defaultValues: { tallaIds: [], precio: '', existenciaMinima: EXISTENCIA_MINIMA_INICIAL, codigoBarras: '', origenCodigoBarras: 'fabricante' },
  })
  const { field, fieldState } = useController({ control, name: 'tallaIds' })
  // Las que ya tiene, aunque estén desactivadas, no se pueden repetir: se activan en su fila.
  const yaTiene = new Set(producto.variantes.map((v) => v.talla.id))
  const disponibles: OpcionTalla[] = (tallas.data ?? []).filter((t) => !yaTiene.has(t.id)).sort((a, b) => a.numero - b.numero)

  const guardar = handleSubmit(async (datos) => {
    setErrorGeneral(null)
    try {
      await agregar.mutateAsync(solicitudAgregarTallas(datos))
      notificar(`${plural(datos.tallaIds.length)} ${datos.tallaIds.length === 1 ? 'agregada' : 'agregadas'}.`)
      alTerminar()
    } catch (error) {
      if (!marcarErroresDelServidor(error, setError, { campos: ['tallaIds', 'precio', 'existenciaMinima', 'codigoBarras'], camposPorCodigo: CODIGOS_DE_TALLAS })) {
        setErrorGeneral(mensajeDeError(error))
      }
    }
  })

  const codigo = (watch('codigoBarras') ?? '').trim()
  const ayudaCodigo =
    codigo === ''
      ? 'Vacío: el sistema genera uno distinto para cada talla.'
      : watch('origenCodigoBarras') === 'generado'
        ? 'Generado por el sistema; lo llevarán todas las tallas nuevas.'
        : 'Lo llevarán todas las tallas nuevas.'

  if (tallas.isPending) return <Cargando texto="Cargando tallas…" />
  if (tallas.isError) return <Aviso tono="error">No se pudieron cargar las tallas. {mensajeDeError(tallas.error)}</Aviso>

  return (
    <form onSubmit={guardar} noValidate className="flex flex-col gap-5">
      {errorGeneral && <Aviso tono="error">{errorGeneral}</Aviso>}
      {disponibles.length === 0 ? (
        <Aviso tono="info">El producto ya tiene todas las tallas activas. Agrega otras en la pestaña Tallas.</Aviso>
      ) : (
        <SeleccionTallas
          leyenda="Tallas que vas a agregar"
          opciones={disponibles}
          elegidas={field.value ?? []}
          alCambiar={field.onChange}
          error={fieldState.error?.message}
        />
      )}
      <div className="grid gap-4 sm:grid-cols-2">
        <Campo
          etiqueta="Precio (Q, opcional)"
          inputMode="decimal"
          autoComplete="off"
          placeholder={producto.precioBase.toFixed(2)}
          ayuda={`Si lo dejas vacío, toman el precio base (${quetzales(producto.precioBase)}).`}
          error={formState.errors.precio?.message}
          {...register('precio')}
        />
        <Campo
          etiqueta="Existencia mínima"
          type="number"
          inputMode="numeric"
          min={0}
          max={EXISTENCIA_MINIMA_MAXIMA}
          step={1}
          ayuda="La misma para todas; después puedes cambiar la de cada una."
          error={formState.errors.existenciaMinima?.message}
          {...register('existenciaMinima', { valueAsNumber: true })}
        />
        <CampoCodigoBarras
          etiqueta="Mismo código para todas (opcional)"
          placeholder="Escanea el de la caja o toca Generar"
          ayuda={ayudaCodigo}
          error={formState.errors.codigoBarras?.message}
          className="sm:col-span-2"
          alGenerar={(nuevo) => {
            setValue('codigoBarras', nuevo, { shouldValidate: formState.isSubmitted })
            setValue('origenCodigoBarras', 'generado')
            clearErrors('codigoBarras')
          }}
          alFallarGenerar={(mensaje) => setError('codigoBarras', { type: 'server', message: mensaje })}
          // El lector de códigos "presiona Enter" al terminar: no debe guardar el formulario.
          onKeyDown={(e) => {
            if (e.key === 'Enter') e.preventDefault()
          }}
          {...register('codigoBarras', { onChange: () => setValue('origenCodigoBarras', 'fabricante') })}
        />
        <CodigosDelProducto
          codigos={codigosDelProducto(producto.variantes)}
          actual={codigo}
          className="sm:col-span-2"
          alElegir={(existente) => {
            setValue('codigoBarras', existente.codigo, { shouldValidate: formState.isSubmitted })
            setValue('origenCodigoBarras', existente.esGenerado ? 'generado' : 'fabricante')
            clearErrors('codigoBarras')
          }}
        />
      </div>
      <PieDialogo>
        <Boton variante="secundario" onClick={alTerminar}>
          Cancelar
        </Boton>
        <Boton type="submit" cargando={formState.isSubmitting} disabled={disponibles.length === 0} requiereConexion>
          Agregar tallas
        </Boton>
      </PieDialogo>
    </form>
  )
}

/** Errores de la API al agregar que tocan la elección de tallas. */
const CODIGOS_DE_TALLAS = {
  'variante.repetida': 'tallaIds',
  'variante.talla_inactiva': 'tallaIds',
  'variante.talla_inexistente': 'tallaIds',
  'variante.sku_repetido': 'tallaIds',
  'variante.codigo_barras_repetido': 'codigoBarras',
} as const

/** El mismo precio para varias tallas de una vez (por ejemplo, de la 37 a la 42). */
export function DialogoPrecioTallas({ producto, abierto, alCerrar }: Props) {
  return (
    <Dialogo
      abierto={abierto}
      alCerrar={alCerrar}
      titulo="Mismo precio para varias tallas"
      descripcion="Marca las tallas y escribe su nuevo precio. Las demás conservan el suyo."
      ancho="amplio"
    >
      <ContenidoPrecio producto={producto} alTerminar={alCerrar} />
    </Dialogo>
  )
}

function ContenidoPrecio({ producto, alTerminar }: { producto: ProductoDetalle; alTerminar: () => void }) {
  const cambiar = useCambiarPrecioVariantes(producto.id)
  const [errorGeneral, setErrorGeneral] = useState<string | null>(null)
  const { control, register, handleSubmit, setError, formState } = useForm<FormularioPrecioTallas, unknown, DatosPrecioTallas>({
    resolver: zodResolver(esquemaPrecioTallas),
    defaultValues: { varianteIds: [], precio: '' },
  })
  const { field, fieldState } = useController({ control, name: 'varianteIds' })
  const opciones: OpcionTalla[] = variantesOrdenadas(producto.variantes).map((v) => ({ id: v.id, numero: v.talla.numero }))

  const guardar = handleSubmit(async (datos) => {
    setErrorGeneral(null)
    try {
      await cambiar.mutateAsync(solicitudPrecioTallas(datos))
      notificar(`Precio de ${plural(datos.varianteIds.length)} cambiado a ${quetzales(Number(datos.precio))}.`)
      alTerminar()
    } catch (error) {
      if (!marcarErroresDelServidor(error, setError, { campos: ['varianteIds', 'precio'] })) {
        setErrorGeneral(mensajeDeError(error))
      }
    }
  })

  return (
    <form onSubmit={guardar} noValidate className="flex flex-col gap-5">
      {errorGeneral && <Aviso tono="error">{errorGeneral}</Aviso>}
      <SeleccionTallas
        leyenda="Tallas que cambian de precio"
        opciones={opciones}
        elegidas={field.value}
        alCambiar={field.onChange}
        error={fieldState.error?.message}
      />
      <Campo
        etiqueta="Nuevo precio (Q)"
        inputMode="decimal"
        autoComplete="off"
        placeholder="0.00"
        className="sm:w-64"
        error={formState.errors.precio?.message}
        {...register('precio')}
      />
      <PieDialogo>
        <Boton variante="secundario" onClick={alTerminar}>
          Cancelar
        </Boton>
        <Boton type="submit" cargando={formState.isSubmitting} requiereConexion>
          Cambiar precio
        </Boton>
      </PieDialogo>
    </form>
  )
}
