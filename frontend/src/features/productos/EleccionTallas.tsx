import { Ruler } from 'lucide-react'
import { useId, useState } from 'react'
import { useFieldArray, useFormContext } from 'react-hook-form'
import { Aviso } from '../../components/ui/Aviso.tsx'
import { Boton } from '../../components/ui/Boton.tsx'
import { Campo } from '../../components/ui/Campo.tsx'
import { Cargando } from '../../components/ui/Cargando.tsx'
import { Tarjeta } from '../../components/ui/Tarjeta.tsx'
import { mensajeDeError } from '../../lib/api.ts'
import { EXISTENCIA_MINIMA_INICIAL, EXISTENCIA_MINIMA_MAXIMA } from '../../lib/reglas.ts'
import { apiTallas } from '../catalogo/api.ts'
import type { TallaResumen } from '../catalogo/tipos.ts'
import { BotonTalla } from './BotonTalla.tsx'
import { CampoCodigoBarras } from './CampoCodigoBarras.tsx'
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
                <BotonTalla key={talla.id} numero={talla.numero} elegida={fields.some((f) => f.tallaId === talla.id)} alAlternar={() => alternar(talla)} />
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
                  <li>
                    Código de barras: escanea el que trae la caja o toca Generar. Varias tallas pueden llevar el mismo (el de su caja); al
                    venderlas se elige la talla. Si lo dejas vacío, el sistema le genera uno propio al guardar.
                  </li>
                </ul>
              </div>
              <AplicarATodas />
              <MismoCodigoParaTodas />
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
      <CodigoDeTalla indice={indice} total={total} />
    </li>
  )
}

/**
 * Código de barras de una talla nueva: el de la caja, uno pedido con "Generar" (queda como generado) o vacío
 * (el sistema lo genera al guardar). Si se edita uno generado, cuenta como de fábrica.
 */
function CodigoDeTalla({ indice, total }: { indice: number; total: number }) {
  const {
    register,
    setFocus,
    setValue,
    setError,
    clearErrors,
    watch,
    formState: { errors, isSubmitted },
  } = useFormContext<FormularioNuevoProducto, unknown, DatosNuevoProducto>()
  const ruta = `tallas.${indice}.codigoBarras` as const
  const rutaOrigen = `tallas.${indice}.origenCodigoBarras` as const
  const esGenerado = watch(rutaOrigen) === 'generado' && watch(ruta) !== ''

  return (
    <CampoCodigoBarras
      etiqueta="Código de barras (opcional)"
      placeholder="Escanéalo o déjalo vacío"
      ayuda={esGenerado ? 'Generado por el sistema.' : undefined}
      error={errors.tallas?.[indice]?.codigoBarras?.message}
      alGenerar={(codigo) => {
        setValue(ruta, codigo, { shouldDirty: true, shouldValidate: isSubmitted })
        setValue(rutaOrigen, 'generado')
        clearErrors(ruta)
      }}
      alFallarGenerar={(mensaje) => setError(ruta, { type: 'server', message: mensaje })}
      onKeyDown={(e) => {
        if (e.key !== 'Enter') return
        e.preventDefault()
        if (indice < total - 1) setFocus(`tallas.${indice + 1}.codigoBarras`)
      }}
      {...register(ruta, {
        onChange: () => setValue(rutaOrigen, 'fabricante'),
      })}
    />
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

/**
 * Un mismo código de barras para todas las tallas marcadas: el de la caja (se escanea una vez) o uno interno con
 * "Generar". Las tallas de un producto pueden compartirlo; al escanearlo se elige la talla (decisión del dueño).
 * Después, cada talla se puede cambiar por separado.
 */
function MismoCodigoParaTodas() {
  const { getValues, setValue, clearErrors, formState } = useFormContext<FormularioNuevoProducto, unknown, DatosNuevoProducto>()
  const [codigo, setCodigo] = useState('')
  const [origen, setOrigen] = useState<OrigenDelFormulario>('fabricante')
  const [error, setError] = useState<string | null>(null)
  const limpio = codigo.trim()

  const aplicar = () => {
    if (limpio === '') return
    getValues('tallas').forEach((_, i) => {
      setValue(`tallas.${i}.codigoBarras`, limpio, { shouldDirty: true, shouldValidate: formState.isSubmitted })
      setValue(`tallas.${i}.origenCodigoBarras`, origen)
      if (!formState.isSubmitted) clearErrors(`tallas.${i}.codigoBarras`)
    })
  }

  return (
    <div className="flex flex-wrap items-end gap-3 rounded-xl bg-crema/50 p-3">
      <CampoCodigoBarras
        etiqueta="Mismo código para todas"
        placeholder="Escanea el de la caja o toca Generar"
        value={codigo}
        ayuda={origen === 'generado' && limpio !== '' ? 'Generado por el sistema.' : undefined}
        error={error ?? undefined}
        onChange={(e) => {
          setCodigo(e.target.value)
          setOrigen('fabricante')
          setError(null)
        }}
        onKeyDown={(e) => {
          if (e.key === 'Enter') {
            e.preventDefault()
            aplicar()
          }
        }}
        alGenerar={(generado) => {
          setCodigo(generado)
          setOrigen('generado')
          setError(null)
        }}
        alFallarGenerar={setError}
        className="w-full sm:w-80"
      />
      <Boton variante="secundario" onClick={aplicar} disabled={limpio === ''}>
        Poner en todas
      </Boton>
    </div>
  )
}

type OrigenDelFormulario = FormularioNuevoProducto['tallas'][number]['origenCodigoBarras']
