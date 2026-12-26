import { Barcode, Check, LoaderCircle, Ruler } from 'lucide-react'
import { useId, useState } from 'react'
import { useFieldArray, useFormContext } from 'react-hook-form'
import { Aviso } from '../../components/ui/Aviso.tsx'
import { Boton } from '../../components/ui/Boton.tsx'
import { Campo } from '../../components/ui/Campo.tsx'
import { Cargando } from '../../components/ui/Cargando.tsx'
import { Tarjeta } from '../../components/ui/Tarjeta.tsx'
import { mensajeDeError } from '../../lib/api.ts'
import { useEnLinea } from '../../lib/conexion.ts'
import { CODIGO_BARRAS_LONGITUD_MAXIMA, EXISTENCIA_MINIMA_INICIAL, EXISTENCIA_MINIMA_MAXIMA } from '../../lib/reglas.ts'
import { apiTallas } from '../catalogo/api.ts'
import type { TallaResumen } from '../catalogo/tipos.ts'
import { useGenerarCodigoBarras } from './api.ts'
import type { DatosNuevoProducto, FormularioNuevoProducto } from './esquemas.ts'
import { existenciaMinimaEscrita, posicionParaTalla } from './tallasElegidas.ts'

/**
 * Tallas del producto nuevo: se marcan de las activas y cada una lleva su existencia mínima
 * (empieza en 1 y se puede cambiar una por una o todas a la vez) y, si la caja lo trae, su código de fábrica.
 */
export function EleccionTallas() {
  const tallas = apiTallas.useParaElegir('activos')
  const {
    control,
    formState: { errors },
  } = useFormContext<FormularioNuevoProducto, unknown, DatosNuevoProducto>()
  const { fields, insert, remove } = useFieldArray({ control, name: 'tallas' })
  const disponibles = [...(tallas.data ?? [])].sort((a, b) => a.numero - b.numero)
  const numeroDe = (id: number) => disponibles.find((t) => t.id === id)?.numero
  const errorDeLista = errors.tallas?.message ?? errors.tallas?.root?.message

  const alternar = (talla: TallaResumen) => {
    const indice = fields.findIndex((f) => f.tallaId === talla.id)
    if (indice === -1) {
      insert(posicionParaTalla(fields, talla, disponibles), {
        tallaId: talla.id,
        existenciaMinima: EXISTENCIA_MINIMA_INICIAL,
        codigoBarras: '',
        origenCodigoBarras: 'fabricante',
      })
    } else {
      remove(indice)
    }
  }

  return (
    <Tarjeta titulo="Tallas" icono={Ruler}>
      {tallas.isPending ? (
        <Cargando texto="Cargando tallas…" />
      ) : tallas.isError ? (
        <Aviso tono="error">No se pudieron cargar las tallas. {mensajeDeError(tallas.error)}</Aviso>
      ) : disponibles.length === 0 ? (
        <Aviso tono="error">No hay tallas activas. Agrégalas o actívalas en la pestaña Tallas.</Aviso>
      ) : (
        <div className="flex flex-col gap-5">
          <fieldset>
            <legend className="text-[13px] font-semibold text-tinta">Marca las tallas que vas a vender</legend>
            <div className="mt-2 flex flex-wrap gap-2">
              {disponibles.map((talla) => (
                <BotonTalla key={talla.id} talla={talla} elegida={fields.some((f) => f.tallaId === talla.id)} alAlternar={() => alternar(talla)} />
              ))}
            </div>
            {errorDeLista && (
              <p role="alert" className="mt-2 text-xs font-semibold text-red-700">
                {errorDeLista}
              </p>
            )}
          </fieldset>

          {fields.length > 0 && (
            <div className="flex flex-col gap-3">
              <div>
                <h3 className="text-[13px] font-semibold text-tinta">Cada talla</h3>
                <ul className="mt-1 list-disc pl-4 text-xs text-gris">
                  <li>Existencia mínima: cuando queden estos pares o menos, la talla aparecerá como bajo mínimo.</li>
                  <li>Código de barras: escanea el que trae la caja o toca Generar. Si lo dejas vacío, el sistema lo genera al guardar.</li>
                </ul>
              </div>
              <AplicarATodas />
              <ul className="flex flex-col divide-y divide-borde-suave rounded-xl border border-borde-suave">
                {fields.map((campo, i) => (
                  <FilaTalla key={campo.id} indice={i} numero={numeroDe(campo.tallaId)} total={fields.length} />
                ))}
              </ul>
            </div>
          )}
        </div>
      )}
    </Tarjeta>
  )
}

/** Al cambiar un código se revisan los de las otras tallas: así el aviso de "repetido" se va al corregir cualquiera de los dos. */
function otrosCodigos(indice: number, total: number): `tallas.${number}.codigoBarras`[] {
  return Array.from({ length: total }, (_, j) => j).filter((j) => j !== indice).map((j) => `tallas.${j}.codigoBarras` as const)
}

type PropsFila = { indice: number; numero: number | undefined; total: number }

/**
 * Una talla marcada: su existencia mínima y su código de barras. El lector de códigos escribe el número y
 * "presiona Enter": en el código, Enter pasa al de la talla siguiente en vez de guardar el formulario.
 */
function FilaTalla({ indice, numero, total }: PropsFila) {
  const {
    register,
    formState: { errors },
  } = useFormContext<FormularioNuevoProducto, unknown, DatosNuevoProducto>()
  const idTitulo = useId()
  const errores = errors.tallas?.[indice]

  return (
    <li role="group" aria-labelledby={idTitulo} className="grid gap-3 p-3 sm:grid-cols-[72px_150px_minmax(0,1fr)] sm:items-start">
      <span id={idTitulo} className="self-center font-bold text-cafe tabular-nums sm:mt-7 sm:self-start">
        Talla {numero ?? '?'}
      </span>
      <Campo
        etiqueta="Existencia mínima"
        type="number"
        inputMode="numeric"
        min={0}
        max={EXISTENCIA_MINIMA_MAXIMA}
        step={1}
        error={errores?.existenciaMinima?.message ?? errores?.tallaId?.message}
        {...register(`tallas.${indice}.existenciaMinima`, { valueAsNumber: true })}
      />
      <CampoCodigoBarras indice={indice} total={total} />
    </li>
  )
}

/**
 * Código de barras de una talla: se escanea el de la caja, se pide uno al sistema con "Generar" (queda como
 * generado) o se deja vacío (el sistema lo genera al guardar). Si se edita uno generado, cuenta como de fábrica.
 */
function CampoCodigoBarras({ indice, total }: { indice: number; total: number }) {
  const {
    register,
    setFocus,
    setValue,
    setError,
    clearErrors,
    watch,
    formState: { errors, isSubmitted },
  } = useFormContext<FormularioNuevoProducto, unknown, DatosNuevoProducto>()
  const generar = useGenerarCodigoBarras()
  const enLinea = useEnLinea()
  const ruta = `tallas.${indice}.codigoBarras` as const
  const rutaOrigen = `tallas.${indice}.origenCodigoBarras` as const
  const esGenerado = watch(rutaOrigen) === 'generado' && watch(ruta) !== ''

  const pedirCodigo = async () => {
    try {
      const { codigo } = await generar.mutateAsync()
      setValue(ruta, codigo, { shouldDirty: true, shouldValidate: isSubmitted })
      setValue(rutaOrigen, 'generado')
      clearErrors(ruta)
    } catch (error) {
      setError(ruta, { type: 'server', message: mensajeDeError(error) })
    }
  }

  return (
    <Campo
      etiqueta="Código de barras (opcional)"
      inputMode="numeric"
      autoComplete="off"
      spellCheck={false}
      maxLength={CODIGO_BARRAS_LONGITUD_MAXIMA}
      placeholder="Escanéalo o déjalo vacío"
      ayuda={esGenerado ? 'Generado por el sistema.' : undefined}
      error={errors.tallas?.[indice]?.codigoBarras?.message}
      onKeyDown={(e) => {
        if (e.key !== 'Enter') return
        e.preventDefault()
        if (indice < total - 1) setFocus(`tallas.${indice + 1}.codigoBarras`)
      }}
      anchoAccesorio="texto"
      accesorio={
        <button
          type="button"
          onClick={pedirCodigo}
          disabled={generar.isPending || !enLinea}
          title={enLinea ? undefined : 'Sin conexión: no se pueden generar códigos'}
          aria-label="Generar código de barras"
          className="inline-flex h-11 min-w-20 cursor-pointer items-center justify-center gap-1.5 rounded-r-[10px] px-3 text-[13px] font-bold text-dorado-oscuro hover:bg-crema focus-visible:outline-2 focus-visible:outline-dorado disabled:cursor-not-allowed disabled:opacity-55"
        >
          {generar.isPending ? <LoaderCircle aria-hidden="true" className="size-4 animate-spin" /> : <Barcode aria-hidden="true" className="size-4" />}
          Generar
        </button>
      }
      {...register(ruta, {
        deps: otrosCodigos(indice, total),
        onChange: () => setValue(rutaOrigen, 'fabricante'),
      })}
    />
  )
}

function BotonTalla({ talla, elegida, alAlternar }: { talla: TallaResumen; elegida: boolean; alAlternar: () => void }) {
  return (
    <button
      type="button"
      aria-pressed={elegida}
      onClick={alAlternar}
      className={`inline-flex min-h-11 min-w-14 cursor-pointer items-center justify-center gap-1 rounded-xl border-[1.5px] px-3 text-[15px] font-bold tabular-nums transition-colors focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-dorado ${
        elegida ? 'border-dorado bg-crema text-cafe' : 'border-borde bg-campo text-tinta hover:border-dorado'
      }`}
    >
      {elegida && <Check aria-hidden="true" className="size-4 text-dorado-oscuro" strokeWidth={2.4} />}
      {talla.numero}
    </button>
  )
}

/** Escribe un valor y lo copia a todas las tallas marcadas. */
function AplicarATodas() {
  const { getValues, setValue, formState } = useFormContext<FormularioNuevoProducto, unknown, DatosNuevoProducto>()
  const [texto, setTexto] = useState(String(EXISTENCIA_MINIMA_INICIAL))
  const valor = existenciaMinimaEscrita(texto, EXISTENCIA_MINIMA_MAXIMA)

  const aplicar = () => {
    if (valor === null) return
    getValues('tallas').forEach((_, i) =>
      setValue(`tallas.${i}.existenciaMinima`, valor, { shouldDirty: true, shouldValidate: formState.isSubmitted }),
    )
  }

  return (
    <div className="flex flex-wrap items-end gap-3 rounded-xl bg-crema/50 p-3">
      <Campo
        etiqueta="Misma existencia mínima para todas"
        type="number"
        inputMode="numeric"
        min={0}
        max={EXISTENCIA_MINIMA_MAXIMA}
        step={1}
        value={texto}
        error={valor === null ? `Escribe un número entero de 0 a ${EXISTENCIA_MINIMA_MAXIMA}.` : undefined}
        onChange={(e) => setTexto(e.target.value)}
        onKeyDown={(e) => {
          if (e.key === 'Enter') {
            e.preventDefault()
            aplicar()
          }
        }}
        className="w-full sm:w-72"
      />
      <Boton variante="secundario" onClick={aplicar} disabled={valor === null}>
        Aplicar a todas
      </Boton>
    </div>
  )
}
