import { Pencil, Plus, ToggleLeft, ToggleRight } from 'lucide-react'
import { useState } from 'react'
import { Aviso } from '../../components/ui/Aviso.tsx'
import { Boton } from '../../components/ui/Boton.tsx'
import { BotonIcono } from '../../components/ui/BotonIcono.tsx'
import { Buscador } from '../../components/ui/Buscador.tsx'
import { Cargando } from '../../components/ui/Cargando.tsx'
import { DialogoConfirmacion } from '../../components/ui/DialogoConfirmacion.tsx'
import { Paginacion } from '../../components/ui/Paginacion.tsx'
import { Pastilla, PastillaEstado } from '../../components/ui/Pastilla.tsx'
import { Segmentado } from '../../components/ui/Segmentado.tsx'
import { ListadoVacio, Tabla, TarjetaListado } from '../../components/ui/Tabla.tsx'
import { mensajeDeError } from '../../lib/api.ts'
import { notificar } from '../../lib/notificaciones.ts'
import { useCambiarEstadoRol, useRoles } from './api.ts'
import { FormularioRol } from './FormularioRol.tsx'
import type { RolResumen } from './tipos.ts'
import { useBusquedaRetardada } from '../../lib/useBusquedaRetardada.ts'
import { OPCIONES_ESTADO, useConsultaEnUrl } from '../../lib/useConsultaEnUrl.ts'

const ENCABEZADOS = ['Rol', 'Permisos', 'Usuarios activos', 'Estado', 'Acciones'] as const

type Formulario = { abierto: false } | { abierto: true; rol?: RolResumen }

export function ListaRoles() {
  const { consulta, cambiar } = useConsultaEnUrl()
  const [texto, setTexto] = useBusquedaRetardada(consulta.busqueda, (busqueda) => cambiar({ busqueda }))
  const roles = useRoles(consulta)
  const [formulario, setFormulario] = useState<Formulario>({ abierto: false })
  const [paraEstado, setParaEstado] = useState<RolResumen | null>(null)

  return (
    <div className="flex flex-col gap-4">
      <div className="flex flex-wrap items-center gap-3">
        <Buscador valor={texto} alCambiar={setTexto} etiqueta="Buscar roles" placeholder="Buscar por nombre" />
        <Segmentado etiqueta="Mostrar" opciones={OPCIONES_ESTADO} valor={consulta.estado} alCambiar={(estado) => cambiar({ estado })} />
        <Boton icono={<Plus aria-hidden="true" className="size-4.5" />} requiereConexion onClick={() => setFormulario({ abierto: true })}>
          Nuevo rol
        </Boton>
      </div>

      <TarjetaListado>
        {roles.isPending ? (
          <Cargando texto="Cargando roles…" />
        ) : roles.isError ? (
          <div className="p-4">
            <Aviso tono="error">No se pudieron cargar los roles. {mensajeDeError(roles.error)}</Aviso>
          </div>
        ) : roles.data.elementos.length === 0 ? (
          <ListadoVacio>{consulta.busqueda ? 'Ningún rol coincide con la búsqueda.' : 'No hay roles en esta lista.'}</ListadoVacio>
        ) : (
          <>
            <Tabla etiqueta="Roles" encabezados={ENCABEZADOS}>
              {roles.data.elementos.map((rol) => (
                <FilaRol key={rol.id} rol={rol} alEditar={() => setFormulario({ abierto: true, rol })} alCambiarEstado={() => setParaEstado(rol)} />
              ))}
            </Tabla>
            <Paginacion
              pagina={roles.data.numeroPagina}
              totalPaginas={roles.data.totalPaginas}
              total={roles.data.total}
              nombres={{ uno: 'rol', varios: 'roles' }}
              alCambiar={(pagina) => cambiar({ pagina })}
            />
          </>
        )}
      </TarjetaListado>

      <FormularioRol abierto={formulario.abierto} rol={formulario.abierto ? formulario.rol : undefined} alCerrar={() => setFormulario({ abierto: false })} />
      <ConfirmarEstado rol={paraEstado} alCerrar={() => setParaEstado(null)} />
    </div>
  )
}

function FilaRol({ rol, alEditar, alCambiarEstado }: { rol: RolResumen; alEditar: () => void; alCambiarEstado: () => void }) {
  const esDeSistema = rol.tipo !== 'normal'
  const conUsuarios = rol.activo && rol.usuariosActivos > 0

  return (
    <tr>
      <td className="px-4 py-3">
        <div className="flex items-center gap-2 font-semibold">
          {rol.nombre}
          {esDeSistema && <Pastilla tono="dorado">Sistema</Pastilla>}
        </div>
        {rol.descripcion && <div className="mt-0.5 max-w-md text-[13px] text-gris">{rol.descripcion}</div>}
      </td>
      <td className="px-4 py-3 whitespace-nowrap tabular-nums">{rol.permisos.length}</td>
      <td className="px-4 py-3 tabular-nums">{rol.usuariosActivos}</td>
      <td className="px-4 py-3">
        <PastillaEstado activo={rol.activo} />
      </td>
      <td className="px-2 py-1">
        <div className="flex justify-end">
          <BotonIcono icono={Pencil} etiqueta={`Editar el rol ${rol.nombre}`} onClick={alEditar} />
          {!esDeSistema && (
            <BotonIcono
              icono={rol.activo ? ToggleRight : ToggleLeft}
              etiqueta={rol.activo ? `Desactivar el rol ${rol.nombre}` : `Activar el rol ${rol.nombre}`}
              title={conUsuarios ? 'No se puede desactivar: tiene usuarios activos.' : undefined}
              disabled={conUsuarios}
              peligro={rol.activo}
              requiereConexion
              onClick={alCambiarEstado}
            />
          )}
        </div>
      </td>
    </tr>
  )
}

function ConfirmarEstado({ rol, alCerrar }: { rol: RolResumen | null; alCerrar: () => void }) {
  const cambiarEstado = useCambiarEstadoRol()
  const desactivar = rol?.activo ?? false

  const cerrar = () => {
    cambiarEstado.reset()
    alCerrar()
  }

  const confirmar = () => {
    if (!rol) return
    cambiarEstado.mutate(
      { id: rol.id, activo: !desactivar },
      {
        onSuccess: () => {
          notificar(desactivar ? `El rol ${rol.nombre} quedó desactivado.` : `El rol ${rol.nombre} quedó activo.`)
          cerrar()
        },
      },
    )
  }

  return (
    <DialogoConfirmacion
      abierto={rol !== null}
      alCerrar={cerrar}
      titulo={desactivar ? 'Desactivar rol' : 'Activar rol'}
      textoConfirmar={desactivar ? 'Desactivar' : 'Activar'}
      alConfirmar={confirmar}
      procesando={cambiarEstado.isPending}
      error={cambiarEstado.isError ? mensajeDeError(cambiarEstado.error) : null}
    >
      {desactivar ? (
        <p>
          El rol <strong>{rol?.nombre}</strong> ya no se podrá asignar a usuarios. Puedes activarlo de nuevo cuando quieras.
        </p>
      ) : (
        <p>
          El rol <strong>{rol?.nombre}</strong> se podrá volver a asignar a usuarios.
        </p>
      )}
    </DialogoConfirmacion>
  )
}
