import { zodResolver } from '@hookform/resolvers/zod'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { Aviso } from '../../components/ui/Aviso.tsx'
import { Boton } from '../../components/ui/Boton.tsx'
import { Campo } from '../../components/ui/Campo.tsx'
import { Dialogo, PieDialogo } from '../../components/ui/Dialogo.tsx'
import { mensajeDeError } from '../../lib/api.ts'
import { marcarErroresDelServidor } from '../../lib/formularios.ts'
import { notificar } from '../../lib/notificaciones.ts'
import { EXISTENCIA_MINIMA_MAXIMA, MEDIDAS_DESCRIPCION_LONGITUD_MAXIMA, SKU_LONGITUD_MAXIMA } from '../../lib/reglas.ts'
import { useActualizarVariante } from './api.ts'
import { CampoCodigoBarras } from './CampoCodigoBarras.tsx'
import { esquemaVariante, solicitudVariante, valoresDeVariante, type DatosVariante, type FormularioVariante } from './esquemas.ts'
import type { VarianteDetalle } from './tipos.ts'
import { CodigosDelProducto } from './CodigosDelProducto.tsx'
import { codigosDelProducto, TEXTO_ORIGEN } from './variantes.ts'

const CAMPOS = [
  'sku',
  'codigoBarras',
  'precio',
  'existenciaMinima',
  'largoPlantillaCm',
  'altoCm',
  'anchoCm',
  'descripcionMedidas',
] as const
const CAMPOS_POR_CODIGO = {
  'variante.sku_repetido': 'sku',
  'variante.codigo_barras_repetido': 'codigoBarras',
} as const

type Props = {
  productoId: number
  variante: VarianteDetalle | null
  /** Todas las tallas del producto, para ofrecer el código que ya llevan las otras. */
  variantes: readonly VarianteDetalle[]
  alCerrar: () => void
}

/** Editar una talla del producto. El número de talla no cambia: compras y ventas apuntan a ella. */
export function DialogoTalla({ productoId, variante, variantes, alCerrar }: Props) {
  return (
    <Dialogo
      abierto={variante !== null}
      alCerrar={alCerrar}
      titulo={`Talla ${variante?.talla.numero ?? ''}`}
      descripcion="El número de talla no cambia. Si se equivocaron de talla, desactívala y agrega la correcta."
      ancho="amplio"
    >
      {variante && <Contenido productoId={productoId} variante={variante} variantes={variantes} alTerminar={alCerrar} />}
    </Dialogo>
  )
}

function Contenido({ productoId, variante, variantes, alTerminar }: Omit<Props, 'variante' | 'alCerrar'> & { variante: VarianteDetalle; alTerminar: () => void }) {
  const actualizar = useActualizarVariante(productoId)
  const [errorGeneral, setErrorGeneral] = useState<string | null>(null)
  const {
    register,
    handleSubmit,
    setValue,
    setError,
    clearErrors,
    watch,
    formState: { errors, isSubmitting, isSubmitted },
  } = useForm<FormularioVariante, unknown, DatosVariante>({
    resolver: zodResolver(esquemaVariante),
    defaultValues: valoresDeVariante(variante),
  })

  const guardar = handleSubmit(async (datos) => {
    setErrorGeneral(null)
    try {
      await actualizar.mutateAsync({ varianteId: variante.id, solicitud: solicitudVariante(datos, variante) })
      notificar(`Talla ${variante.talla.numero} guardada.`)
      alTerminar()
    } catch (error) {
      if (!marcarErroresDelServidor(error, setError, { campos: CAMPOS, camposPorCodigo: CAMPOS_POR_CODIGO })) {
        setErrorGeneral(mensajeDeError(error))
      }
    }
  })

  const codigo = (watch('codigoBarras') ?? '').trim()
  const ayudaCodigo = textoDelCodigo(codigo, watch('origenCodigoBarras'), variante)

  return (
    <form onSubmit={guardar} noValidate className="flex flex-col gap-4">
      {errorGeneral && <Aviso tono="error">{errorGeneral}</Aviso>}
      <div className="grid gap-4 sm:grid-cols-2">
        <Campo
          etiqueta="SKU"
          autoComplete="off"
          autoCapitalize="characters"
          spellCheck={false}
          maxLength={SKU_LONGITUD_MAXIMA}
          error={errors.sku?.message}
          {...register('sku')}
        />
        <CampoCodigoBarras
          etiqueta="Código de barras"
          placeholder="Escanéalo o toca Generar"
          ayuda={ayudaCodigo}
          error={errors.codigoBarras?.message}
          alGenerar={(nuevo) => {
            setValue('codigoBarras', nuevo, { shouldDirty: true, shouldValidate: isSubmitted })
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
          codigos={codigosDelProducto(variantes.filter((v) => v.id !== variante.id))}
          actual={codigo}
          className="sm:col-span-2"
          alElegir={(existente) => {
            setValue('codigoBarras', existente.codigo, { shouldDirty: true, shouldValidate: isSubmitted })
            setValue('origenCodigoBarras', existente.esGenerado ? 'generado' : 'fabricante')
            clearErrors('codigoBarras')
          }}
        />
        <Campo
          etiqueta="Precio (Q)"
          inputMode="decimal"
          autoComplete="off"
          placeholder="0.00"
          error={errors.precio?.message}
          {...register('precio')}
        />
        <Campo
          etiqueta="Existencia mínima"
          type="number"
          inputMode="numeric"
          min={0}
          max={EXISTENCIA_MINIMA_MAXIMA}
          step={1}
          ayuda="Con estos pares o menos, la talla aparecerá como bajo mínimo."
          error={errors.existenciaMinima?.message}
          {...register('existenciaMinima', { valueAsNumber: true })}
        />
      </div>

      <fieldset className="flex flex-col gap-4 rounded-xl border border-borde-suave p-4">
        <legend className="px-1 text-[13px] font-semibold text-tinta">Medidas en centímetros (opcionales)</legend>
        <p className="-mt-2 text-xs text-gris">La misma talla varía entre marcas: las medidas ayudan a elegir sin probarse.</p>
        <div className="grid gap-4 sm:grid-cols-3">
          <Campo etiqueta="Largo de plantilla" inputMode="decimal" autoComplete="off" placeholder="Ej.: 25.5" error={errors.largoPlantillaCm?.message} {...register('largoPlantillaCm')} />
          <Campo etiqueta="Alto" inputMode="decimal" autoComplete="off" error={errors.altoCm?.message} {...register('altoCm')} />
          <Campo etiqueta="Ancho" inputMode="decimal" autoComplete="off" error={errors.anchoCm?.message} {...register('anchoCm')} />
        </div>
        <Campo
          etiqueta="Descripción de las medidas"
          autoComplete="off"
          maxLength={MEDIDAS_DESCRIPCION_LONGITUD_MAXIMA}
          placeholder="Ej.: horma angosta, queda justo"
          error={errors.descripcionMedidas?.message}
          {...register('descripcionMedidas')}
        />
      </fieldset>

      <PieDialogo>
        <Boton variante="secundario" onClick={alTerminar}>
          Cancelar
        </Boton>
        <Boton type="submit" cargando={isSubmitting} requiereConexion>
          Guardar cambios
        </Boton>
      </PieDialogo>
    </form>
  )
}

/** Qué pasará con el código al guardar, para que no haya sorpresas (mismas reglas que solicitudVariante). */
function textoDelCodigo(codigo: string, origen: FormularioVariante['origenCodigoBarras'], original: VarianteDetalle): string {
  if (codigo === '') return 'Sin código de barras, la talla no se podrá escanear en el punto de venta.'
  if (codigo === original.codigoBarras && original.origenCodigoBarras) return `${TEXTO_ORIGEN[original.origenCodigoBarras]}.`
  return origen === 'generado' ? 'Generado por el sistema.' : 'Se guardará como código de fábrica.'
}
