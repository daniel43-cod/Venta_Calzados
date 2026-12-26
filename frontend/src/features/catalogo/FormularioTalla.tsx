import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { Aviso } from '../../components/ui/Aviso.tsx'
import { Campo } from '../../components/ui/Campo.tsx'
import { Dialogo } from '../../components/ui/Dialogo.tsx'
import { TALLA_MAXIMA, TALLA_MINIMA } from '../../lib/reglas.ts'
import { apiTallas } from './api.ts'
import { esquemaTalla, type DatosTalla } from './esquemas.ts'
import type { PropsFormulario } from './ListaCatalogo.tsx'
import { NOMBRES_TALLA } from './nombres.ts'
import { PieFormulario } from './PieFormulario.tsx'
import type { TallaResumen } from './tipos.ts'
import { useGuardarCatalogo } from './useGuardarCatalogo.ts'

export function FormularioTalla({ abierto, alCerrar, elemento }: PropsFormulario<TallaResumen>) {
  return (
    <Dialogo
      abierto={abierto}
      alCerrar={alCerrar}
      titulo={elemento ? `Editar talla ${elemento.numero}` : 'Nueva talla'}
      descripcion="La talla es el número entero que trae la caja. Las medidas exactas se anotan en cada variante."
    >
      <Contenido elemento={elemento} alTerminar={alCerrar} />
    </Dialogo>
  )
}

function Contenido({ elemento, alTerminar }: { elemento?: TallaResumen; alTerminar: () => void }) {
  const {
    register,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<DatosTalla>({ resolver: zodResolver(esquemaTalla), defaultValues: elemento ? { numero: elemento.numero } : undefined })
  const { guardar, errorGeneral } = useGuardarCatalogo(apiTallas, elemento, {
    campos: ['numero'],
    camposPorCodigo: { 'talla.repetida': 'numero' },
    setError,
    nombres: NOMBRES_TALLA,
    nombreDe: (datos) => String(datos.numero),
    alTerminar,
  })

  return (
    <form onSubmit={handleSubmit(guardar)} noValidate className="flex flex-col gap-4">
      {errorGeneral && <Aviso tono="error">{errorGeneral}</Aviso>}
      <Campo
        etiqueta="Talla"
        type="number"
        inputMode="numeric"
        min={TALLA_MINIMA}
        max={TALLA_MAXIMA}
        step={1}
        placeholder="40"
        autoFocus
        error={errors.numero?.message}
        {...register('numero', { valueAsNumber: true })}
      />
      <PieFormulario editando={elemento !== undefined} guardando={isSubmitting} alCancelar={alTerminar} />
    </form>
  )
}
