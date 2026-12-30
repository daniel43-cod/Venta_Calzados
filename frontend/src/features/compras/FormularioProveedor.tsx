import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { Aviso } from '../../components/ui/Aviso.tsx'
import { Campo } from '../../components/ui/Campo.tsx'
import { Dialogo } from '../../components/ui/Dialogo.tsx'
import { CORREO_LONGITUD_MAXIMA, DIRECCION_LONGITUD_MAXIMA, PROVEEDOR_NOMBRE_LONGITUD_MAXIMA, TELEFONO_LONGITUD } from '../../lib/reglas.ts'
import type { PropsFormulario } from '../catalogo/ListaCatalogo.tsx'
import { PieFormulario } from '../catalogo/PieFormulario.tsx'
import { useGuardarCatalogo } from '../catalogo/useGuardarCatalogo.ts'
import { apiProveedores } from './api.ts'
import { esquemaProveedor, valoresDeProveedor, type DatosProveedor, type FormularioProveedor as Formulario } from './esquemas.ts'
import { NOMBRES_PROVEEDOR } from './nombres.ts'
import type { ProveedorResumen } from './tipos.ts'

const CAMPOS = ['nombre', 'nit', 'telefono', 'correo', 'direccion'] as const

/** Crear o editar un proveedor. Solo el nombre es obligatorio y no se repite; el NIT sí se puede repetir. */
export function FormularioProveedor({ abierto, alCerrar, elemento }: PropsFormulario<ProveedorResumen>) {
  return (
    <Dialogo
      abierto={abierto}
      alCerrar={alCerrar}
      titulo={elemento ? 'Editar proveedor' : 'Nuevo proveedor'}
      descripcion="Solo el nombre es obligatorio."
      ancho="amplio"
    >
      <Contenido elemento={elemento} alTerminar={alCerrar} />
    </Dialogo>
  )
}

function Contenido({ elemento, alTerminar }: { elemento?: ProveedorResumen; alTerminar: () => void }) {
  const {
    register,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<Formulario, unknown, DatosProveedor>({ resolver: zodResolver(esquemaProveedor), defaultValues: valoresDeProveedor(elemento) })
  const { guardar, errorGeneral } = useGuardarCatalogo(apiProveedores, elemento, {
    campos: CAMPOS,
    camposPorCodigo: { 'proveedor.nombre_repetido': 'nombre' },
    setError,
    nombres: NOMBRES_PROVEEDOR,
    nombreDe: (datos) => datos.nombre,
    alTerminar,
  })

  return (
    <form onSubmit={handleSubmit(guardar)} noValidate className="flex flex-col gap-4">
      {errorGeneral && <Aviso tono="error">{errorGeneral}</Aviso>}
      <Campo
        etiqueta="Nombre"
        placeholder="Por ejemplo: Distribuidora El Sol"
        autoComplete="off"
        autoFocus
        maxLength={PROVEEDOR_NOMBRE_LONGITUD_MAXIMA}
        error={errors.nombre?.message}
        {...register('nombre')}
      />
      <div className="grid gap-4 sm:grid-cols-2">
        <Campo
          etiqueta="NIT (opcional)"
          placeholder="576937-K"
          autoComplete="off"
          autoCapitalize="characters"
          spellCheck={false}
          ayuda="Con o sin guion; el último es el dígito verificador."
          error={errors.nit?.message}
          {...register('nit')}
        />
        <Campo
          etiqueta="Teléfono (opcional)"
          inputMode="numeric"
          autoComplete="off"
          placeholder="55551234"
          maxLength={TELEFONO_LONGITUD}
          error={errors.telefono?.message}
          {...register('telefono')}
        />
      </div>
      <Campo
        etiqueta="Correo (opcional)"
        type="email"
        inputMode="email"
        autoComplete="off"
        placeholder="ventas@proveedor.com"
        maxLength={CORREO_LONGITUD_MAXIMA}
        error={errors.correo?.message}
        {...register('correo')}
      />
      <Campo
        etiqueta="Dirección (opcional)"
        autoComplete="off"
        maxLength={DIRECCION_LONGITUD_MAXIMA}
        error={errors.direccion?.message}
        {...register('direccion')}
      />
      <PieFormulario editando={elemento !== undefined} guardando={isSubmitting} alCancelar={alTerminar} />
    </form>
  )
}
