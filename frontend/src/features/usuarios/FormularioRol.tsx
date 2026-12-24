import { zodResolver } from '@hookform/resolvers/zod'
import { useState } from 'react'
import { Controller, useForm } from 'react-hook-form'
import { Aviso } from '../../components/ui/Aviso.tsx'
import { Boton } from '../../components/ui/Boton.tsx'
import { Campo } from '../../components/ui/Campo.tsx'
import { Cargando } from '../../components/ui/Cargando.tsx'
import { Dialogo, PieDialogo } from '../../components/ui/Dialogo.tsx'
import { mensajeDeError } from '../../lib/api.ts'
import { marcarErroresDelServidor } from '../../lib/formularios.ts'
import { notificar } from '../../lib/notificaciones.ts'
import { ROL_DESCRIPCION_LONGITUD_MAXIMA, ROL_NOMBRE_LONGITUD_MAXIMA } from '../../lib/reglas.ts'
import { usePerfil } from '../sesion/perfil.ts'
import type { PerfilUsuario } from '../sesion/tipos.ts'
import { useActualizarRol, useCatalogoPermisos, useCrearRol } from './api.ts'
import { esquemaRol, type DatosRol } from './esquemas.ts'
import { MatrizPermisos } from './MatrizPermisos.tsx'
import type { ModuloDePermisos, RolResumen } from './tipos.ts'

const CAMPOS = ['nombre', 'descripcion'] as const
const CAMPOS_POR_CODIGO = { 'rol.nombre_en_uso': 'nombre' } as const

type Props = { abierto: boolean; alCerrar: () => void; rol?: RolResumen }

/** Crear o editar un rol. Del rol Administrador (solo lo ve el superadmin) únicamente cambian los permisos. */
export function FormularioRol({ abierto, alCerrar, rol }: Props) {
  const esDeSistema = rol !== undefined && rol.tipo !== 'normal'
  return (
    <Dialogo
      abierto={abierto}
      alCerrar={alCerrar}
      ancho="amplio"
      titulo={rol ? `Editar rol ${rol.nombre}` : 'Nuevo rol'}
      descripcion={esDeSistema ? 'Es un rol del sistema: su nombre no cambia, solo sus permisos.' : 'Elige qué puede hacer quien tenga este rol.'}
    >
      <Contenido rol={rol} alTerminar={alCerrar} />
    </Dialogo>
  )
}

function Contenido({ rol, alTerminar }: { rol?: RolResumen; alTerminar: () => void }) {
  const actor = usePerfil()
  const catalogo = useCatalogoPermisos()

  if (catalogo.isError) return <Aviso tono="error">No se pudo cargar el catálogo de permisos. {mensajeDeError(catalogo.error)}</Aviso>
  if (catalogo.isPending || !actor) return <Cargando texto="Cargando permisos…" />
  return <Formulario rol={rol} actor={actor} modulos={catalogo.data} alTerminar={alTerminar} />
}

type PropsFormulario = { rol?: RolResumen; actor: PerfilUsuario; modulos: ModuloDePermisos[]; alTerminar: () => void }

function Formulario({ rol, actor, modulos, alTerminar }: PropsFormulario) {
  const esDeSistema = rol !== undefined && rol.tipo !== 'normal'
  const crear = useCrearRol()
  const actualizar = useActualizarRol(rol?.id ?? 0)
  const [errorGeneral, setErrorGeneral] = useState<string | null>(null)
  const {
    register,
    control,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<DatosRol>({
    resolver: zodResolver(esquemaRol),
    defaultValues: { nombre: rol?.nombre ?? '', descripcion: rol?.descripcion ?? '', permisos: rol?.permisos ?? [] },
  })

  const enviar = handleSubmit(async (datos) => {
    setErrorGeneral(null)
    try {
      if (rol) {
        await actualizar.mutateAsync(datos)
        notificar(`Rol ${datos.nombre} guardado.`)
      } else {
        await crear.mutateAsync(datos)
        notificar(`Rol ${datos.nombre} creado.`)
      }
      alTerminar()
    } catch (error) {
      if (!marcarErroresDelServidor(error, setError, { campos: CAMPOS, camposPorCodigo: CAMPOS_POR_CODIGO })) {
        setErrorGeneral(mensajeDeError(error))
      }
    }
  })

  return (
    <form onSubmit={enviar} noValidate className="flex flex-col gap-4">
      {errorGeneral && <Aviso tono="error">{errorGeneral}</Aviso>}
      <div className="grid gap-4 sm:grid-cols-[1fr_1.6fr]">
        <Campo
          etiqueta="Nombre"
          autoComplete="off"
          maxLength={ROL_NOMBRE_LONGITUD_MAXIMA}
          readOnly={esDeSistema}
          error={errors.nombre?.message}
          {...register('nombre')}
        />
        <Campo
          etiqueta="Descripción (opcional)"
          autoComplete="off"
          maxLength={ROL_DESCRIPCION_LONGITUD_MAXIMA}
          readOnly={esDeSistema}
          error={errors.descripcion?.message}
          {...register('descripcion')}
        />
      </div>

      <Controller
        control={control}
        name="permisos"
        render={({ field }) => (
          <MatrizPermisos modulos={modulos} seleccionados={field.value} alCambiar={field.onChange} tipoRol={rol?.tipo ?? 'normal'} actor={actor} />
        )}
      />

      <PieDialogo>
        <Boton variante="secundario" onClick={alTerminar}>
          Cancelar
        </Boton>
        <Boton type="submit" cargando={isSubmitting} requiereConexion>
          {rol ? 'Guardar cambios' : 'Crear rol'}
        </Boton>
      </PieDialogo>
    </form>
  )
}
