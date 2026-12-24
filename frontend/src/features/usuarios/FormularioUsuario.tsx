import { zodResolver } from '@hookform/resolvers/zod'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { Aviso } from '../../components/ui/Aviso.tsx'
import { Boton } from '../../components/ui/Boton.tsx'
import { Campo, CampoContrasena } from '../../components/ui/Campo.tsx'
import { CampoSeleccion } from '../../components/ui/CampoSeleccion.tsx'
import { Dialogo, PieDialogo } from '../../components/ui/Dialogo.tsx'
import { mensajeDeError } from '../../lib/api.ts'
import { marcarErroresDelServidor } from '../../lib/formularios.ts'
import { notificar } from '../../lib/notificaciones.ts'
import { CONTRASENA_LONGITUD_MINIMA, NOMBRE_USUARIO_LONGITUD_MAXIMA, TELEFONO_LONGITUD } from '../../lib/reglas.ts'
import { AccionesContrasena } from './AccionesContrasena.tsx'
import { useActualizarUsuario, useCrearUsuario, useRolesAsignables } from './api.ts'
import { esquemaUsuario, type DatosFormularioUsuario } from './esquemas.ts'
import type { RolAsignable, UsuarioResumen } from './tipos.ts'

const CAMPOS = ['nombre', 'apellido', 'telefono', 'nombreUsuario', 'contrasena', 'rolId'] as const
const CAMPOS_POR_CODIGO = {
  'usuario.nombre_usuario_en_uso': 'nombreUsuario',
  'usuario.telefono_en_uso': 'telefono',
  'usuario.rol_inexistente': 'rolId',
  'usuario.rol_no_asignable': 'rolId',
  'rol.inactivo': 'rolId',
} as const

type Props = {
  abierto: boolean
  alCerrar: () => void
  /** Sin usuario, el formulario crea uno nuevo. */
  usuario?: UsuarioResumen
}

/** El rol actual se muestra aunque ya no sea asignable (por ejemplo, si se desactivó). */
function opcionesDeRol(asignables: RolAsignable[], usuario?: UsuarioResumen): RolAsignable[] {
  if (!usuario || asignables.some((r) => r.id === usuario.rol.id)) return asignables
  return [{ id: usuario.rol.id, nombre: `${usuario.rol.nombre} (no disponible)` }, ...asignables]
}

/** Crear o editar un usuario. Sobre uno mismo solo cambian nombre, apellido y teléfono. */
export function FormularioUsuario({ abierto, alCerrar, usuario }: Props) {
  return (
    <Dialogo
      abierto={abierto}
      alCerrar={alCerrar}
      titulo={usuario ? 'Editar usuario' : 'Nuevo usuario'}
      descripcion={usuario ? `${usuario.nombre} ${usuario.apellido}` : 'Todos los campos son obligatorios.'}
    >
      <Campos usuario={usuario} alTerminar={alCerrar} />
    </Dialogo>
  )
}

function Campos({ usuario, alTerminar }: { usuario?: UsuarioResumen; alTerminar: () => void }) {
  const esEdicion = usuario !== undefined
  const esUnoMismo = usuario !== undefined && !usuario.puedeGestionar
  const roles = useRolesAsignables()
  const crear = useCrearUsuario()
  const actualizar = useActualizarUsuario(usuario?.id ?? 0)
  const [errorGeneral, setErrorGeneral] = useState<string | null>(null)
  const [contrasenaVisible, setContrasenaVisible] = useState(false)

  const {
    register,
    handleSubmit,
    setError,
    setValue,
    watch,
    formState: { errors, isSubmitting },
  } = useForm<DatosFormularioUsuario>({
    resolver: zodResolver(esquemaUsuario(esEdicion ? 'editar' : 'crear')),
    defaultValues: usuario
      ? { nombre: usuario.nombre, apellido: usuario.apellido, telefono: usuario.telefono, nombreUsuario: usuario.nombreUsuario, rolId: usuario.rol.id }
      : { nombre: '', apellido: '', telefono: '', nombreUsuario: '', contrasena: '' },
  })

  const enviar = handleSubmit(async ({ contrasena, ...datos }) => {
    setErrorGeneral(null)
    try {
      if (esEdicion) {
        await actualizar.mutateAsync(datos)
        notificar('Cambios guardados.')
      } else {
        await crear.mutateAsync({ ...datos, contrasena: contrasena ?? '' })
        notificar('Usuario creado.')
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
      {roles.isError && <Aviso tono="error">No se pudieron cargar los roles. {mensajeDeError(roles.error)}</Aviso>}

      <div className="grid gap-4 sm:grid-cols-2">
        <Campo etiqueta="Nombre" autoComplete="off" error={errors.nombre?.message} {...register('nombre')} />
        <Campo etiqueta="Apellido" autoComplete="off" error={errors.apellido?.message} {...register('apellido')} />
      </div>
      <div className="grid gap-4 sm:grid-cols-2">
        <Campo
          etiqueta="Teléfono"
          inputMode="numeric"
          autoComplete="off"
          maxLength={TELEFONO_LONGITUD}
          ayuda={`${TELEFONO_LONGITUD} dígitos, sin espacios ni guiones.`}
          error={errors.telefono?.message}
          {...register('telefono')}
        />
        <Campo
          etiqueta="Nombre de usuario"
          autoComplete="off"
          autoCapitalize="none"
          spellCheck={false}
          maxLength={NOMBRE_USUARIO_LONGITUD_MAXIMA}
          readOnly={esUnoMismo}
          ayuda={esUnoMismo ? 'Solo lo cambia quien te administra.' : 'Con este nombre inicia sesión. Ej.: ana.lopez'}
          error={errors.nombreUsuario?.message}
          {...register('nombreUsuario')}
        />
      </div>

      {esUnoMismo ? (
        <Campo etiqueta="Rol" value={usuario.rol.nombre} readOnly ayuda="Nadie cambia su propio rol." />
      ) : (
        <CampoSeleccion
          etiqueta="Rol"
          disabled={roles.isPending}
          error={errors.rolId?.message}
          {...register('rolId', { setValueAs: (valor: string) => (valor === '' ? undefined : Number(valor)) })}
        >
          <option value="">{roles.isPending ? 'Cargando roles…' : 'Elige un rol'}</option>
          {opcionesDeRol(roles.data ?? [], usuario).map((rol) => (
            <option key={rol.id} value={rol.id}>
              {rol.nombre}
            </option>
          ))}
        </CampoSeleccion>
      )}

      {!esEdicion && (
        <>
          <CampoContrasena
            etiqueta="Contraseña"
            autoComplete="new-password"
            ayuda={`Al menos ${CONTRASENA_LONGITUD_MINIMA} caracteres. Entrégasela a la persona en privado.`}
            error={errors.contrasena?.message}
            visible={contrasenaVisible}
            alCambiarVisible={setContrasenaVisible}
            {...register('contrasena')}
          />
          <AccionesContrasena
            contrasena={watch('contrasena') ?? ''}
            alGenerar={(contrasena) => {
              setValue('contrasena', contrasena, { shouldValidate: true, shouldDirty: true })
              setContrasenaVisible(true)
            }}
          />
        </>
      )}

      <PieDialogo>
        <Boton variante="secundario" onClick={alTerminar}>
          Cancelar
        </Boton>
        <Boton type="submit" cargando={isSubmitting} requiereConexion>
          {esEdicion ? 'Guardar cambios' : 'Crear usuario'}
        </Boton>
      </PieDialogo>
    </form>
  )
}
