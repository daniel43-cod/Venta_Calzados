import { Pencil, Plus, ToggleLeft, ToggleRight } from 'lucide-react'
import { useState, type ComponentType, type ReactNode } from 'react'
import { Aviso } from '../../components/ui/Aviso.tsx'
import { Boton } from '../../components/ui/Boton.tsx'
import { BotonIcono } from '../../components/ui/BotonIcono.tsx'
import { Buscador } from '../../components/ui/Buscador.tsx'
import { Cargando } from '../../components/ui/Cargando.tsx'
import { DialogoConfirmacion } from '../../components/ui/DialogoConfirmacion.tsx'
import { Paginacion } from '../../components/ui/Paginacion.tsx'
import { PastillaEstado } from '../../components/ui/Pastilla.tsx'
import { Segmentado } from '../../components/ui/Segmentado.tsx'
import { ListadoVacio, Tabla, TarjetaListado } from '../../components/ui/Tabla.tsx'
import { mensajeDeError } from '../../lib/api.ts'
import { notificar } from '../../lib/notificaciones.ts'
import { useBusquedaRetardada } from '../../lib/useBusquedaRetardada.ts'
import { OPCIONES_ESTADO, OPCIONES_ESTADO_FEMENINO, useConsultaEnUrl } from '../../lib/useConsultaEnUrl.ts'
import { tieneAlguno, usePerfil } from '../sesion/perfil.ts'
import { Permisos, type Permiso } from '../sesion/permisos.ts'
import type { ApiListado } from './api.ts'
import type { ConEstado } from './tipos.ts'

/** Cómo se nombra lo que lista la pestaña, para los textos ("la marca", "las marcas", "activa"). */
export type Nombres = { uno: string; varios: string; femenino: boolean }

export type PropsFormulario<T> = { abierto: boolean; alCerrar: () => void; elemento?: T }

type Props<T extends ConEstado> = {
  api: ApiListado<T>
  nombres: Nombres
  /** Columnas propias de la pestaña; Estado y Acciones se agregan solas. */
  encabezados: readonly string[]
  celdas: (elemento: T) => ReactNode
  nombreDe: (elemento: T) => string
  buscador: { etiqueta: string; placeholder: string; numerico?: boolean }
  Formulario: ComponentType<PropsFormulario<T>>
  /** Qué deja de pasar al desactivar (por ejemplo, "ya no se podrá elegir en productos nuevos"). */
  efectoDesactivar: string
  /** Quién ve los botones de cambio; por defecto, productos.gestionar (el catálogo). */
  permisoGestionar?: Permiso
}

type EstadoFormulario<T> = { abierto: false } | { abierto: true; elemento?: T }

/**
 * Listado de una pestaña del catálogo: búsqueda, filtro de estado, paginación, crear, editar y activar o desactivar.
 * Quien solo tiene productos.ver lo consulta sin botones de cambio (la API también lo impide).
 */
export function ListaCatalogo<T extends ConEstado>({
  api,
  nombres,
  encabezados,
  celdas,
  nombreDe,
  buscador,
  Formulario,
  efectoDesactivar,
  permisoGestionar = Permisos.ProductosGestionar,
}: Props<T>) {
  const perfil = usePerfil()
  const puedeGestionar = tieneAlguno(perfil, [permisoGestionar])
  const { consulta, cambiar } = useConsultaEnUrl()
  const [texto, setTexto] = useBusquedaRetardada(consulta.busqueda, (busqueda) => cambiar({ busqueda }))
  const lista = api.useLista(consulta)
  const [formulario, setFormulario] = useState<EstadoFormulario<T>>({ abierto: false })
  const [paraEstado, setParaEstado] = useState<T | null>(null)
  const columnas = [...encabezados, 'Estado', ...(puedeGestionar ? ['Acciones'] : [])]

  return (
    <div className="flex flex-col gap-4">
      <div className="flex flex-wrap items-center gap-3">
        <Buscador
          valor={texto}
          alCambiar={setTexto}
          etiqueta={buscador.etiqueta}
          placeholder={buscador.placeholder}
          inputMode={buscador.numerico ? 'numeric' : undefined}
        />
        <Segmentado
          etiqueta="Mostrar"
          opciones={nombres.femenino ? OPCIONES_ESTADO_FEMENINO : OPCIONES_ESTADO}
          valor={consulta.estado}
          alCambiar={(estado) => cambiar({ estado })}
        />
        {puedeGestionar && (
          <Boton icono={<Plus aria-hidden="true" className="size-4.5" />} requiereConexion onClick={() => setFormulario({ abierto: true })}>
            {nombres.femenino ? 'Nueva' : 'Nuevo'} {nombres.uno}
          </Boton>
        )}
      </div>

      <TarjetaListado>
        {lista.isPending ? (
          <Cargando texto={`Cargando ${nombres.varios}…`} />
        ) : lista.isError ? (
          <div className="p-4">
            <Aviso tono="error">
              No se pudieron cargar {nombres.femenino ? 'las' : 'los'} {nombres.varios}. {mensajeDeError(lista.error)}
            </Aviso>
          </div>
        ) : lista.data.elementos.length === 0 ? (
          <ListadoVacio>
            {consulta.busqueda ? `Ningún resultado para “${consulta.busqueda}”.` : `No hay ${nombres.varios} en esta lista.`}
          </ListadoVacio>
        ) : (
          <>
            <Tabla etiqueta={nombres.varios} encabezados={columnas}>
              {lista.data.elementos.map((elemento) => (
                <tr key={elemento.id}>
                  {celdas(elemento)}
                  <td className="px-4 py-3">
                    <PastillaEstado activo={elemento.activo} femenino={nombres.femenino} />
                  </td>
                  {puedeGestionar && (
                    <td className="px-2 py-1">
                      <div className="flex justify-end">
                        <BotonIcono
                          icono={Pencil}
                          etiqueta={`Editar ${nombres.uno} ${nombreDe(elemento)}`}
                          requiereConexion
                          onClick={() => setFormulario({ abierto: true, elemento })}
                        />
                        <BotonIcono
                          icono={elemento.activo ? ToggleRight : ToggleLeft}
                          etiqueta={`${elemento.activo ? 'Desactivar' : 'Activar'} ${nombres.uno} ${nombreDe(elemento)}`}
                          peligro={elemento.activo}
                          requiereConexion
                          onClick={() => setParaEstado(elemento)}
                        />
                      </div>
                    </td>
                  )}
                </tr>
              ))}
            </Tabla>
            <Paginacion
              pagina={lista.data.numeroPagina}
              totalPaginas={lista.data.totalPaginas}
              total={lista.data.total}
              nombres={{ uno: nombres.uno, varios: nombres.varios }}
              alCambiar={(pagina) => cambiar({ pagina })}
            />
          </>
        )}
      </TarjetaListado>

      {puedeGestionar && (
        <>
          <Formulario
            abierto={formulario.abierto}
            elemento={formulario.abierto ? formulario.elemento : undefined}
            alCerrar={() => setFormulario({ abierto: false })}
          />
          <ConfirmarEstado
            api={api}
            elemento={paraEstado}
            nombres={nombres}
            nombreDe={nombreDe}
            efectoDesactivar={efectoDesactivar}
            alCerrar={() => setParaEstado(null)}
          />
        </>
      )}
    </div>
  )
}

type PropsConfirmar<T extends ConEstado> = Pick<Props<T>, 'api' | 'nombres' | 'nombreDe' | 'efectoDesactivar'> & {
  elemento: T | null
  alCerrar: () => void
}

function ConfirmarEstado<T extends ConEstado>({ api, elemento, nombres, nombreDe, efectoDesactivar, alCerrar }: PropsConfirmar<T>) {
  const cambiarEstado = api.useCambiarEstado()
  const desactivar = elemento?.activo ?? false
  const articulo = nombres.femenino ? 'La' : 'El'
  const quedo = desactivar ? (nombres.femenino ? 'desactivada' : 'desactivado') : nombres.femenino ? 'activa' : 'activo'
  const nombre = elemento ? nombreDe(elemento) : ''

  const cerrar = () => {
    cambiarEstado.reset()
    alCerrar()
  }

  const confirmar = () => {
    if (!elemento) return
    cambiarEstado.mutate(
      { id: elemento.id, activo: !desactivar },
      {
        onSuccess: () => {
          notificar(`${articulo} ${nombres.uno} ${nombre} quedó ${quedo}.`)
          cerrar()
        },
      },
    )
  }

  return (
    <DialogoConfirmacion
      abierto={elemento !== null}
      alCerrar={cerrar}
      titulo={`${desactivar ? 'Desactivar' : 'Activar'} ${nombres.uno}`}
      textoConfirmar={desactivar ? 'Desactivar' : 'Activar'}
      alConfirmar={confirmar}
      procesando={cambiarEstado.isPending}
      error={cambiarEstado.isError ? mensajeDeError(cambiarEstado.error) : null}
    >
      {desactivar ? (
        <p>
          {articulo} {nombres.uno} <strong>{nombre}</strong> {efectoDesactivar}. Lo que ya {nombres.femenino ? 'la' : 'lo'} usa no cambia, y
          puedes {nombres.femenino ? 'activarla' : 'activarlo'} de nuevo cuando quieras.
        </p>
      ) : (
        <p>
          {articulo} {nombres.uno} <strong>{nombre}</strong> se podrá volver a elegir.
        </p>
      )}
    </DialogoConfirmacion>
  )
}
