import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { Aviso } from '../../components/ui/Aviso.tsx'
import { Campo } from '../../components/ui/Campo.tsx'
import { Dialogo } from '../../components/ui/Dialogo.tsx'
import { CATALOGO_NOMBRE_LONGITUD_MAXIMA } from '../../lib/reglas.ts'
import type { ApiCatalogo } from './api.ts'
import { esquemaNombre, type DatosNombre } from './esquemas.ts'
import type { Nombres, PropsFormulario } from './ListaCatalogo.tsx'
import { PieFormulario } from './PieFormulario.tsx'
import type { ElementoCatalogo } from './tipos.ts'
import { useGuardarCatalogo } from './useGuardarCatalogo.ts'

type Config = { api: ApiCatalogo<ElementoCatalogo, DatosNombre>; nombres: Nombres; codigoRepetido: string; ejemplo: string }

/** Formulario de marcas y categorías: solo el nombre, único sin distinguir mayúsculas. */
export function crearFormularioNombre(config: Config) {
  return function FormularioNombre({ abierto, alCerrar, elemento }: PropsFormulario<ElementoCatalogo>) {
    const titulo = elemento ? `Editar ${config.nombres.uno}` : `${config.nombres.femenino ? 'Nueva' : 'Nuevo'} ${config.nombres.uno}`
    return (
      <Dialogo abierto={abierto} alCerrar={alCerrar} titulo={titulo}>
        <Contenido config={config} elemento={elemento} alTerminar={alCerrar} />
      </Dialogo>
    )
  }
}

function Contenido({ config, elemento, alTerminar }: { config: Config; elemento?: ElementoCatalogo; alTerminar: () => void }) {
  const {
    register,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<DatosNombre>({ resolver: zodResolver(esquemaNombre), defaultValues: { nombre: elemento?.nombre ?? '' } })
  const { guardar, errorGeneral } = useGuardarCatalogo(config.api, elemento, {
    campos: ['nombre'],
    camposPorCodigo: { [config.codigoRepetido]: 'nombre' },
    setError,
    nombres: config.nombres,
    nombreDe: (datos) => datos.nombre,
    alTerminar,
  })

  return (
    <form onSubmit={handleSubmit(guardar)} noValidate className="flex flex-col gap-4">
      {errorGeneral && <Aviso tono="error">{errorGeneral}</Aviso>}
      <Campo
        etiqueta="Nombre"
        placeholder={config.ejemplo}
        autoComplete="off"
        autoFocus
        maxLength={CATALOGO_NOMBRE_LONGITUD_MAXIMA}
        error={errors.nombre?.message}
        {...register('nombre')}
      />
      <PieFormulario editando={elemento !== undefined} guardando={isSubmitting} alCancelar={alTerminar} />
    </form>
  )
}
