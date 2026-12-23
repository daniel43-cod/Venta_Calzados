import { zodResolver } from '@hookform/resolvers/zod'
import { LogIn, UserRound } from 'lucide-react'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router'
import { Aviso } from '../../components/ui/Aviso.tsx'
import { Boton } from '../../components/ui/Boton.tsx'
import { Campo, CampoContrasena } from '../../components/ui/Campo.tsx'
import { Cargando } from '../../components/ui/Cargando.tsx'
import { mensajeDeError } from '../../lib/api.ts'
import { fechaLarga, saludo } from '../../lib/fechas.ts'
import { useAlmacenSesion } from './almacenSesion.ts'
import { esquemaInicioSesion, type DatosFormularioInicioSesion } from './esquemas.ts'
import { IlustracionZapato } from './IlustracionZapato.tsx'
import { useRestaurarSesion } from './RutaProtegida.tsx'
import { iniciarSesion } from './servicioSesion.ts'

const RUTA_PANEL = '/admin'

/** Solo se regresa a rutas del panel: evita redirigir a otro sitio con un enlace manipulado. */
function destinoSeguro(estado: unknown): string {
  const desde = (estado as { desde?: unknown } | null)?.desde
  return typeof desde === 'string' && desde.startsWith(`${RUTA_PANEL}/`) ? desde : RUTA_PANEL
}

function Monograma({ tamano }: { tamano: 'grande' | 'pequeno' }) {
  const clases = tamano === 'grande' ? 'size-14 text-3xl' : 'size-10.5 text-[22px]'
  return (
    <div className={`flex shrink-0 items-center justify-center rounded-full border-[1.5px] border-dorado font-serif font-semibold text-dorado-claro ${clases}`}>
      C
    </div>
  )
}

/** Panel de marca (pantallas grandes): cuero oscuro, costura dorada y el zapato. */
function PanelDeMarca() {
  return (
    <aside aria-hidden="true" className="fondo-cuero hidden w-[44%] max-w-140 p-5 lg:flex">
      <div className="flex flex-1 flex-col rounded-2xl border border-dashed border-[#8A6A3A] p-10 text-hueso">
        <div className="flex items-center gap-3">
          <Monograma tamano="pequeno" />
          <div>
            <div className="font-serif text-[19px] leading-tight font-semibold">Ceniza</div>
            <div className="text-[11px] tracking-[0.14em] text-arena uppercase">Calzado · Purulhá</div>
          </div>
        </div>
        <div className="flex flex-1 items-center justify-center py-8">
          <IlustracionZapato className="w-full max-w-90" />
        </div>
        <div>
          <p className="font-serif text-[40px] leading-tight font-semibold">Calzados Ceniza</p>
          <div className="mt-4 h-px w-24 border-t border-dashed border-dorado" />
        </div>
      </div>
    </aside>
  )
}

/** Franja de marca para celular y tableta. */
function FranjaDeMarca() {
  return (
    <div aria-hidden="true" className="fondo-cuero p-3 lg:hidden">
      <div className="flex items-center gap-3 rounded-2xl border border-dashed border-[#8A6A3A] px-4 pt-4 pb-14 text-hueso">
        <Monograma tamano="pequeno" />
        <div>
          <div className="font-serif text-xl leading-tight font-semibold">Calzados Ceniza</div>
          <div className="text-[11px] tracking-[0.14em] text-arena uppercase">Calzado · Purulhá</div>
        </div>
      </div>
    </div>
  )
}

export function PaginaInicioSesion() {
  const estado = useAlmacenSesion((s) => s.estado)
  const ubicacion = useLocation()
  const navegar = useNavigate()
  const [errorGeneral, setErrorGeneral] = useState<string | null>(null)
  const {
    register,
    handleSubmit,
    formState: { errors, isSubmitting },
  } = useForm<DatosFormularioInicioSesion>({ resolver: zodResolver(esquemaInicioSesion) })
  useRestaurarSesion()

  if (estado === 'verificando') {
    return <Cargando pantallaCompleta />
  }
  if (estado === 'iniciada') {
    return <Navigate to={destinoSeguro(ubicacion.state)} replace />
  }

  const enviar = handleSubmit(async (datos) => {
    setErrorGeneral(null)
    try {
      await iniciarSesion(datos)
      await navegar(destinoSeguro(ubicacion.state), { replace: true })
    } catch (error) {
      setErrorGeneral(mensajeDeError(error))
    }
  })

  return (
    <div className="flex min-h-screen flex-col bg-hueso lg:flex-row">
      <PanelDeMarca />
      <FranjaDeMarca />

      <main className="flex flex-1 flex-col items-center px-4 pb-6 lg:justify-center lg:px-8 lg:py-10">
        <div className="w-full max-w-105 -mt-10 motion-safe:animate-aparecer lg:mt-0">
          <div className="rounded-2xl border border-borde-suave bg-white p-2.5 shadow-[0_1px_2px_rgba(26,23,20,0.04),0_16px_40px_rgba(26,23,20,0.09)]">
            <div className="rounded-xl border border-dashed border-[#DCC79F] px-6 py-8 sm:px-8">
              <p className="text-xs font-semibold tracking-[0.14em] text-dorado-oscuro uppercase">{fechaLarga()}</p>
              <h1 className="mt-1 font-serif text-[32px] leading-tight font-semibold">{saludo()}</h1>
              <p className="mt-2 text-sm text-gris">Entra al panel con tu nombre de usuario y contraseña.</p>

              <form onSubmit={enviar} noValidate className="mt-7 flex flex-col gap-4">
                {errorGeneral && <Aviso tono="error">{errorGeneral}</Aviso>}
                <Campo
                  etiqueta="Nombre de usuario"
                  icono={UserRound}
                  autoComplete="username"
                  autoCapitalize="none"
                  spellCheck={false}
                  autoFocus
                  error={errors.nombreUsuario?.message}
                  {...register('nombreUsuario')}
                />
                <CampoContrasena etiqueta="Contraseña" autoComplete="current-password" error={errors.contrasena?.message} {...register('contrasena')} />
                <Boton
                  type="submit"
                  cargando={isSubmitting}
                  requiereConexion
                  icono={<LogIn aria-hidden="true" className="size-4.5" />}
                  className="mt-2 h-12 text-[15px]"
                >
                  Entrar
                </Boton>
              </form>
            </div>
          </div>
        </div>
        <footer className="mt-8 text-center text-xs text-gris lg:mt-10">Calzados Ceniza · Purulhá, Baja Verapaz</footer>
      </main>
    </div>
  )
}
