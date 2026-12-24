import { zodResolver } from '@hookform/resolvers/zod'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { Aviso } from '../../components/ui/Aviso.tsx'
import { Boton } from '../../components/ui/Boton.tsx'
import { CampoContrasena } from '../../components/ui/Campo.tsx'
import { Dialogo, PieDialogo } from '../../components/ui/Dialogo.tsx'
import { mensajeDeError } from '../../lib/api.ts'
import { marcarErroresDelServidor } from '../../lib/formularios.ts'
import { notificar } from '../../lib/notificaciones.ts'
import { CONTRASENA_LONGITUD_MINIMA } from '../../lib/reglas.ts'
import { AccionesContrasena } from './AccionesContrasena.tsx'
import { useRestablecerContrasena } from './api.ts'
import { esquemaRestablecerContrasena, type DatosRestablecerContrasena } from './esquemas.ts'
import type { UsuarioResumen } from './tipos.ts'

const CAMPOS = ['contrasenaNueva'] as const

type Props = { usuario: UsuarioResumen | null; alCerrar: () => void }

/** Asigna una contraseña nueva a un usuario de nivel inferior. No se le obliga a cambiarla. */
export function DialogoContrasena({ usuario, alCerrar }: Props) {
  return (
    <Dialogo
      abierto={usuario !== null}
      alCerrar={alCerrar}
      titulo="Restablecer contraseña"
      descripcion={usuario && `${usuario.nombre} ${usuario.apellido} (${usuario.nombreUsuario})`}
    >
      {usuario && <Formulario usuario={usuario} alTerminar={alCerrar} />}
    </Dialogo>
  )
}

function Formulario({ usuario, alTerminar }: { usuario: UsuarioResumen; alTerminar: () => void }) {
  const restablecer = useRestablecerContrasena(usuario.id)
  const [errorGeneral, setErrorGeneral] = useState<string | null>(null)
  const [visible, setVisible] = useState(false)
  const {
    register,
    handleSubmit,
    setError,
    setValue,
    watch,
    formState: { errors, isSubmitting },
  } = useForm<DatosRestablecerContrasena>({ resolver: zodResolver(esquemaRestablecerContrasena) })

  const enviar = handleSubmit(async ({ contrasenaNueva }) => {
    setErrorGeneral(null)
    try {
      await restablecer.mutateAsync(contrasenaNueva)
      notificar(`Contraseña de ${usuario.nombre} restablecida.`)
      alTerminar()
    } catch (error) {
      if (!marcarErroresDelServidor(error, setError, { campos: CAMPOS })) setErrorGeneral(mensajeDeError(error))
    }
  })

  return (
    <form onSubmit={enviar} noValidate className="flex flex-col gap-4">
      {errorGeneral && <Aviso tono="error">{errorGeneral}</Aviso>}
      <Aviso tono="info">Se cerrarán sus sesiones abiertas. Entrégale la contraseña nueva en privado.</Aviso>
      <CampoContrasena
        etiqueta="Contraseña nueva"
        autoComplete="new-password"
        ayuda={`Al menos ${CONTRASENA_LONGITUD_MINIMA} caracteres.`}
        error={errors.contrasenaNueva?.message}
        visible={visible}
        alCambiarVisible={setVisible}
        {...register('contrasenaNueva')}
      />
      <AccionesContrasena
        contrasena={watch('contrasenaNueva') ?? ''}
        alGenerar={(contrasena) => {
          // La generada se pone también en la confirmación: no hay que escribirla dos veces.
          setValue('contrasenaNueva', contrasena, { shouldValidate: true, shouldDirty: true })
          setValue('confirmacion', contrasena, { shouldValidate: true, shouldDirty: true })
          setVisible(true)
        }}
      />
      <CampoContrasena etiqueta="Repite la contraseña nueva" autoComplete="new-password" error={errors.confirmacion?.message} {...register('confirmacion')} />
      <PieDialogo>
        <Boton variante="secundario" onClick={alTerminar}>
          Cancelar
        </Boton>
        <Boton type="submit" cargando={isSubmitting} requiereConexion>
          Restablecer
        </Boton>
      </PieDialogo>
    </form>
  )
}
