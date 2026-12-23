import { zodResolver } from '@hookform/resolvers/zod'
import { useMutation } from '@tanstack/react-query'
import { KeyRound, UserRound } from 'lucide-react'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { Aviso } from '../../components/ui/Aviso.tsx'
import { Boton } from '../../components/ui/Boton.tsx'
import { CampoContrasena } from '../../components/ui/Campo.tsx'
import { Cargando } from '../../components/ui/Cargando.tsx'
import { Tarjeta } from '../../components/ui/Tarjeta.tsx'
import { api, ErrorApi, mensajeDeError } from '../../lib/api.ts'
import { marcarErroresDelServidor } from '../../lib/formularios.ts'
import { EncabezadoPagina } from '../admin/EncabezadoPagina.tsx'
import { usePerfil } from '../sesion/perfil.ts'
import type { PerfilUsuario } from '../sesion/tipos.ts'
import { esquemaCambioContrasena, type DatosCambioContrasena } from './esquemas.ts'

const CODIGO_CONTRASENA_ACTUAL_INCORRECTA = 'sesion.contrasena_actual_incorrecta'
const CAMPOS_DEL_SERVIDOR = ['contrasenaActual', 'contrasenaNueva'] as const

function Dato({ etiqueta, valor }: { etiqueta: string; valor: string }) {
  return (
    <div className="flex flex-col gap-0.5">
      <dt className="text-xs font-semibold tracking-[0.08em] text-gris uppercase">{etiqueta}</dt>
      <dd className="text-[15px] font-medium">{valor}</dd>
    </div>
  )
}

function MisDatos({ perfil }: { perfil: PerfilUsuario }) {
  return (
    <Tarjeta titulo="Mis datos" icono={UserRound}>
      <dl className="grid gap-4 sm:grid-cols-2">
        <Dato etiqueta="Nombre" valor={`${perfil.nombre} ${perfil.apellido}`} />
        <Dato etiqueta="Nombre de usuario" valor={perfil.nombreUsuario} />
        <Dato etiqueta="Teléfono" valor={perfil.telefono} />
        <Dato etiqueta="Rol" valor={perfil.rol.nombre} />
      </dl>
      <p className="mt-4 text-xs text-gris">Si algún dato está mal, pídele a un administrador que lo corrija.</p>
    </Tarjeta>
  )
}

function CambiarContrasena() {
  const [cambiada, setCambiada] = useState(false)
  const {
    register,
    handleSubmit,
    reset,
    setError,
    formState: { errors },
  } = useForm<DatosCambioContrasena>({ resolver: zodResolver(esquemaCambioContrasena) })

  const cambio = useMutation({
    mutationFn: ({ contrasenaActual, contrasenaNueva }: DatosCambioContrasena) =>
      api<void>('/autenticacion/contrasena', { metodo: 'PUT', cuerpo: { contrasenaActual, contrasenaNueva } }),
    onSuccess: () => {
      reset()
      setCambiada(true)
    },
    onError: (error) => {
      if (error instanceof ErrorApi && error.codigo === CODIGO_CONTRASENA_ACTUAL_INCORRECTA) {
        setError('contrasenaActual', { message: error.message }, { shouldFocus: true })
        return
      }
      marcarErroresDelServidor(error, CAMPOS_DEL_SERVIDOR, setError)
    },
  })

  const enviar = handleSubmit((datos) => {
    setCambiada(false)
    cambio.mutate(datos)
  })
  const errorGeneral =
    cambio.isError && !(cambio.error instanceof ErrorApi && (cambio.error.codigo === CODIGO_CONTRASENA_ACTUAL_INCORRECTA || Object.keys(cambio.error.errores).length > 0))

  return (
    <Tarjeta titulo="Cambiar mi contraseña" icono={KeyRound}>
      <form onSubmit={enviar} noValidate className="flex flex-col gap-4">
        {cambiada && <Aviso tono="exito">Listo, tu contraseña cambió. Se cerró tu sesión en los demás equipos.</Aviso>}
        {errorGeneral && <Aviso tono="error">{mensajeDeError(cambio.error)}</Aviso>}
        <CampoContrasena etiqueta="Contraseña actual" autoComplete="current-password" error={errors.contrasenaActual?.message} {...register('contrasenaActual')} />
        <CampoContrasena
          etiqueta="Contraseña nueva"
          autoComplete="new-password"
          ayuda="Al menos 8 caracteres."
          error={errors.contrasenaNueva?.message}
          {...register('contrasenaNueva')}
        />
        <CampoContrasena etiqueta="Repite la contraseña nueva" autoComplete="new-password" error={errors.confirmacion?.message} {...register('confirmacion')} />
        <Boton type="submit" cargando={cambio.isPending} requiereConexion className="self-start">
          Cambiar contraseña
        </Boton>
      </form>
    </Tarjeta>
  )
}

/** Mi cuenta: cualquier usuario con sesión ve sus datos y cambia su propia contraseña. */
export function MiCuenta() {
  const perfil = usePerfil()

  return (
    <>
      <EncabezadoPagina titulo="Mi cuenta" />
      {perfil ? (
        <div className="grid max-w-5xl items-start gap-5 lg:grid-cols-2">
          <MisDatos perfil={perfil} />
          <CambiarContrasena />
        </div>
      ) : (
        <Cargando />
      )}
    </>
  )
}
