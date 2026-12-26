import { KeyRound, Pencil, Plus, UserCheck, UserX } from 'lucide-react'
import { useState } from 'react'
import { Aviso } from '../../components/ui/Aviso.tsx'
import { Boton } from '../../components/ui/Boton.tsx'
import { BotonIcono } from '../../components/ui/BotonIcono.tsx'
import { Buscador } from '../../components/ui/Buscador.tsx'
import { Cargando } from '../../components/ui/Cargando.tsx'
import { DialogoConfirmacion } from '../../components/ui/DialogoConfirmacion.tsx'
import { Iniciales } from '../../components/ui/Iniciales.tsx'
import { Paginacion } from '../../components/ui/Paginacion.tsx'
import { Pastilla, PastillaEstado } from '../../components/ui/Pastilla.tsx'
import { Segmentado } from '../../components/ui/Segmentado.tsx'
import { ListadoVacio, Tabla, TarjetaListado } from '../../components/ui/Tabla.tsx'
import { mensajeDeError } from '../../lib/api.ts'
import { notificar } from '../../lib/notificaciones.ts'
import { useCambiarEstadoUsuario, useUsuarios } from './api.ts'
import { DialogoContrasena } from './DialogoContrasena.tsx'
import { FormularioUsuario } from './FormularioUsuario.tsx'
import type { UsuarioResumen } from './tipos.ts'
import { useBusquedaRetardada } from '../../lib/useBusquedaRetardada.ts'
import { OPCIONES_ESTADO, useConsultaEnUrl } from '../../lib/useConsultaEnUrl.ts'

const ENCABEZADOS = ['Usuario', 'Teléfono', 'Rol', 'Estado', 'Acciones'] as const

/** "41112222" → "4111 2222", más fácil de leer y dictar. */
function telefonoLegible(telefono: string): string {
  return `${telefono.slice(0, 4)} ${telefono.slice(4)}`
}

type Formulario = { abierto: false } | { abierto: true; usuario?: UsuarioResumen }

export function ListaUsuarios() {
  const { consulta, cambiar } = useConsultaEnUrl()
  const [texto, setTexto] = useBusquedaRetardada(consulta.busqueda, (busqueda) => cambiar({ busqueda }))
  const usuarios = useUsuarios(consulta)

  const [formulario, setFormulario] = useState<Formulario>({ abierto: false })
  const [paraContrasena, setParaContrasena] = useState<UsuarioResumen | null>(null)
  const [paraEstado, setParaEstado] = useState<UsuarioResumen | null>(null)

  return (
    <div className="flex flex-col gap-4">
      <div className="flex flex-wrap items-center gap-3">
        <Buscador valor={texto} alCambiar={setTexto} etiqueta="Buscar usuarios" placeholder="Buscar por nombre, usuario o teléfono" />
        <Segmentado etiqueta="Mostrar" opciones={OPCIONES_ESTADO} valor={consulta.estado} alCambiar={(estado) => cambiar({ estado })} />
        <Boton icono={<Plus aria-hidden="true" className="size-4.5" />} requiereConexion onClick={() => setFormulario({ abierto: true })}>
          Nuevo usuario
        </Boton>
      </div>

      <TarjetaListado>
        {usuarios.isPending ? (
          <Cargando texto="Cargando usuarios…" />
        ) : usuarios.isError ? (
          <div className="p-4">
            <Aviso tono="error">No se pudieron cargar los usuarios. {mensajeDeError(usuarios.error)}</Aviso>
          </div>
        ) : usuarios.data.elementos.length === 0 ? (
          <ListadoVacio>{consulta.busqueda ? 'Ningún usuario coincide con la búsqueda.' : 'No hay usuarios en esta lista.'}</ListadoVacio>
        ) : (
          <>
            <Tabla etiqueta="Usuarios" encabezados={ENCABEZADOS}>
              {usuarios.data.elementos.map((usuario) => (
                <FilaUsuario
                  key={usuario.id}
                  usuario={usuario}
                  alEditar={() => setFormulario({ abierto: true, usuario })}
                  alRestablecer={() => setParaContrasena(usuario)}
                  alCambiarEstado={() => setParaEstado(usuario)}
                />
              ))}
            </Tabla>
            <Paginacion
              pagina={usuarios.data.numeroPagina}
              totalPaginas={usuarios.data.totalPaginas}
              total={usuarios.data.total}
              nombres={{ uno: 'usuario', varios: 'usuarios' }}
              alCambiar={(pagina) => cambiar({ pagina })}
            />
          </>
        )}
      </TarjetaListado>

      <FormularioUsuario
        abierto={formulario.abierto}
        usuario={formulario.abierto ? formulario.usuario : undefined}
        alCerrar={() => setFormulario({ abierto: false })}
      />
      <DialogoContrasena usuario={paraContrasena} alCerrar={() => setParaContrasena(null)} />
      <ConfirmarEstado usuario={paraEstado} alCerrar={() => setParaEstado(null)} />
    </div>
  )
}

type PropsFila = { usuario: UsuarioResumen; alEditar: () => void; alRestablecer: () => void; alCambiarEstado: () => void }

function FilaUsuario({ usuario, alEditar, alRestablecer, alCambiarEstado }: PropsFila) {
  const nombre = `${usuario.nombre} ${usuario.apellido}`
  return (
    <tr>
      <td className="px-4 py-2.5">
        <div className="flex items-center gap-3">
          <Iniciales nombre={usuario.nombre} apellido={usuario.apellido} />
          <div className="min-w-0">
            <div className="flex items-center gap-2 font-semibold">
              {nombre}
              {!usuario.puedeGestionar && <Pastilla tono="dorado">Tú</Pastilla>}
            </div>
            <div className="text-[13px] text-gris">{usuario.nombreUsuario}</div>
          </div>
        </div>
      </td>
      <td className="px-4 py-2.5 whitespace-nowrap tabular-nums">{telefonoLegible(usuario.telefono)}</td>
      <td className="px-4 py-2.5">{usuario.rol.nombre}</td>
      <td className="px-4 py-2.5">
        <PastillaEstado activo={usuario.activo} />
      </td>
      <td className="px-2 py-1">
        <div className="flex justify-end">
          <BotonIcono icono={Pencil} etiqueta={`Editar a ${nombre}`} onClick={alEditar} />
          {usuario.puedeGestionar && (
            <>
              <BotonIcono icono={KeyRound} etiqueta={`Restablecer la contraseña de ${nombre}`} requiereConexion onClick={alRestablecer} />
              <BotonIcono
                icono={usuario.activo ? UserX : UserCheck}
                etiqueta={usuario.activo ? `Desactivar a ${nombre}` : `Activar a ${nombre}`}
                peligro={usuario.activo}
                requiereConexion
                onClick={alCambiarEstado}
              />
            </>
          )}
        </div>
      </td>
    </tr>
  )
}

function ConfirmarEstado({ usuario, alCerrar }: { usuario: UsuarioResumen | null; alCerrar: () => void }) {
  const cambiarEstado = useCambiarEstadoUsuario()
  const desactivar = usuario?.activo ?? false
  const nombre = usuario ? `${usuario.nombre} ${usuario.apellido}` : ''

  const cerrar = () => {
    cambiarEstado.reset()
    alCerrar()
  }

  const confirmar = () => {
    if (!usuario) return
    cambiarEstado.mutate(
      { id: usuario.id, activo: !desactivar },
      {
        onSuccess: () => {
          notificar(desactivar ? `${nombre} quedó desactivado.` : `${nombre} quedó activo.`)
          cerrar()
        },
      },
    )
  }

  return (
    <DialogoConfirmacion
      abierto={usuario !== null}
      alCerrar={cerrar}
      titulo={desactivar ? 'Desactivar usuario' : 'Activar usuario'}
      textoConfirmar={desactivar ? 'Desactivar' : 'Activar'}
      alConfirmar={confirmar}
      procesando={cambiarEstado.isPending}
      error={cambiarEstado.isError ? mensajeDeError(cambiarEstado.error) : null}
    >
      {desactivar ? (
        <p>
          <strong>{nombre}</strong> no podrá entrar al sistema y se cerrarán sus sesiones abiertas. Sus registros se conservan y puedes
          activarlo de nuevo cuando quieras.
        </p>
      ) : (
        <p>
          <strong>{nombre}</strong> podrá volver a entrar con su nombre de usuario y contraseña.
        </p>
      )}
    </DialogoConfirmacion>
  )
}
