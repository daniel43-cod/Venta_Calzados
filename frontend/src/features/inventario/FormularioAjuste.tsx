import { zodResolver } from '@hookform/resolvers/zod'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { AreaTexto } from '../../components/ui/AreaTexto.tsx'
import { Aviso } from '../../components/ui/Aviso.tsx'
import { Boton } from '../../components/ui/Boton.tsx'
import { Campo } from '../../components/ui/Campo.tsx'
import { PieDialogo } from '../../components/ui/Dialogo.tsx'
import { Segmentado } from '../../components/ui/Segmentado.tsx'
import { mensajeDeError } from '../../lib/api.ts'
import { marcarErroresDelServidor } from '../../lib/formularios.ts'
import { notificar } from '../../lib/notificaciones.ts'
import { AJUSTE_CANTIDAD_MAXIMA, MOTIVO_LONGITUD_MAXIMA } from '../../lib/reglas.ts'
import { useRegistrarAjuste } from './api.ts'
import { esquemaAjuste, paresDespues, type DatosAjuste, type FormularioAjuste as Formulario } from './esquemas.ts'
import { textoPares } from './existencia.ts'
import type { ExistenciaTalla, TipoAjuste } from './tipos.ts'

const CAMPOS = ['cantidad', 'motivo'] as const
/** Los rechazos de la API por la cantidad se muestran junto al campo. */
const CAMPOS_POR_CODIGO = {
  'inventario.existencia_insuficiente': 'cantidad',
  'inventario.conteo_sin_diferencia': 'cantidad',
  'inventario.sin_costo': 'cantidad',
} as const

const OPCIONES_TIPO = [
  { valor: 'salida', texto: 'Sacar pares' },
  { valor: 'entrada', texto: 'Agregar pares' },
  { valor: 'conteo', texto: 'Contar' },
] as const satisfies readonly { valor: TipoAjuste; texto: string }[]

const TEXTOS: Record<TipoAjuste, { cantidad: string; motivo: string }> = {
  salida: { cantidad: 'Pares que salen', motivo: 'Por ejemplo: par de exhibición dañado' },
  entrada: { cantidad: 'Pares que entran', motivo: 'Por ejemplo: aparecieron en bodega' },
  conteo: { cantidad: 'Pares contados', motivo: 'Por ejemplo: conteo de fin de mes' },
}

type Props = { existencia: ExistenciaTalla; alTerminar: () => void; alCancelar: () => void }

/**
 * Ajuste de una talla: sacar o agregar pares, o escribir cuántos se contaron (el sistema calcula la diferencia).
 * Lo que entra va al costo promedio; una talla sin compras no recibe pares (la API lo rechaza).
 */
export function FormularioAjuste({ existencia, alTerminar, alCancelar }: Props) {
  const ajustar = useRegistrarAjuste(existencia.varianteId)
  const [errorGeneral, setErrorGeneral] = useState<string | null>(null)
  const {
    register,
    handleSubmit,
    setValue,
    setError,
    watch,
    formState: { errors, isSubmitting, isSubmitted },
  } = useForm<Formulario, unknown, DatosAjuste>({
    resolver: zodResolver(esquemaAjuste),
    defaultValues: { tipo: 'salida', cantidad: Number.NaN, motivo: '' },
  })
  const tipo = watch('tipo')
  const quedaran = paresDespues(existencia.cantidad, tipo, watch('cantidad'))

  const guardar = handleSubmit(async (datos) => {
    setErrorGeneral(null)
    try {
      const resultado = await ajustar.mutateAsync(datos)
      notificar(`Talla ${existencia.talla}: quedaron ${textoPares(resultado.existenciaDespues)}.`)
      alTerminar()
    } catch (error) {
      if (!marcarErroresDelServidor(error, setError, { campos: CAMPOS, camposPorCodigo: CAMPOS_POR_CODIGO })) {
        setErrorGeneral(mensajeDeError(error))
      }
    }
  })

  return (
    <form onSubmit={guardar} noValidate className="flex flex-col gap-4">
      {errorGeneral && <Aviso tono="error">{errorGeneral}</Aviso>}
      <Segmentado
        etiqueta="Tipo de ajuste"
        opciones={OPCIONES_TIPO}
        valor={tipo}
        alCambiar={(nuevo) => setValue('tipo', nuevo, { shouldValidate: isSubmitted })}
      />
      <Campo
        etiqueta={TEXTOS[tipo].cantidad}
        inputMode="numeric"
        autoComplete="off"
        min={0}
        max={AJUSTE_CANTIDAD_MAXIMA}
        type="number"
        error={errors.cantidad?.message}
        ayuda={ayudaCantidad(existencia.cantidad, quedaran)}
        {...register('cantidad', { valueAsNumber: true })}
      />
      <AreaTexto
        etiqueta="Motivo"
        rows={3}
        maxLength={MOTIVO_LONGITUD_MAXIMA}
        placeholder={TEXTOS[tipo].motivo}
        ayuda="Obligatorio. Queda en el historial de la talla."
        error={errors.motivo?.message}
        {...register('motivo')}
      />
      <PieDialogo>
        <Boton variante="fantasma" onClick={alCancelar}>
          Cancelar
        </Boton>
        <Boton type="submit" cargando={isSubmitting} requiereConexion>
          Guardar ajuste
        </Boton>
      </PieDialogo>
    </form>
  )
}

/** "Hoy hay 3 pares; quedarán 2.", para revisar antes de guardar. */
function ayudaCantidad(actuales: number, quedaran: number | null): string {
  const hoy = `Hoy hay ${textoPares(actuales)}`
  if (quedaran === null) return `${hoy}.`
  if (quedaran < 0) return `${hoy}: no alcanzan para sacar tantos.`
  return `${hoy}; quedarán ${textoPares(quedaran)}.`
}
