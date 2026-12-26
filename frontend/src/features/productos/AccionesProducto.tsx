import { Globe, GlobeLock, ToggleLeft, ToggleRight } from 'lucide-react'
import { useState } from 'react'
import { BotonIcono } from '../../components/ui/BotonIcono.tsx'
import { DialogoConfirmacion } from '../../components/ui/DialogoConfirmacion.tsx'
import { mensajeDeError } from '../../lib/api.ts'
import { notificar } from '../../lib/notificaciones.ts'
import { PIDE_CONFIRMACION, TEXTO_HECHO, accionDeEstado, accionDePublicacion, motivoParaNoPublicar, type AccionProducto } from './accionesProducto.ts'
import { useCambiarEstadoProducto, useCambiarPublicacion } from './api.ts'
import type { ProductoResumen } from './tipos.ts'

export type SolicitudAccion = { accion: AccionProducto; producto: ProductoResumen }

/**
 * Publicar, despublicar, activar y desactivar desde la lista. Las acciones que quitan el producto de la vista
 * de los clientes esperan confirmación; las demás se hacen al tocar el botón. El error de una acción directa
 * se muestra arriba de la lista; el de una confirmada, dentro de su diálogo.
 */
export function useAccionesProducto() {
  const publicacion = useCambiarPublicacion()
  const estado = useCambiarEstadoProducto()
  const [porConfirmar, setPorConfirmar] = useState<SolicitudAccion | null>(null)
  const [errorDirecto, setErrorDirecto] = useState<string | null>(null)

  const realizar = async ({ accion, producto }: SolicitudAccion) => {
    if (accion === 'publicar' || accion === 'despublicar') {
      await publicacion.mutateAsync({ id: producto.id, publicado: accion === 'publicar' })
    } else {
      await estado.mutateAsync({ id: producto.id, activo: accion === 'activar' })
    }
    notificar(TEXTO_HECHO[accion])
  }

  const pedir = (solicitud: SolicitudAccion) => {
    setErrorDirecto(null)
    publicacion.reset()
    estado.reset()
    if (PIDE_CONFIRMACION[solicitud.accion]) {
      setPorConfirmar(solicitud)
      return
    }
    realizar(solicitud).catch((error: unknown) => setErrorDirecto(`${solicitud.producto.nombre}: ${mensajeDeError(error)}`))
  }

  const confirmar = () => {
    if (!porConfirmar) return
    realizar(porConfirmar).then(
      () => setPorConfirmar(null),
      () => undefined, // el error queda en la mutación y se muestra en el diálogo
    )
  }

  const errorDelDialogo = publicacion.error ?? estado.error
  return {
    pedir,
    errorDirecto,
    procesando: publicacion.isPending || estado.isPending,
    confirmacion: {
      solicitud: porConfirmar,
      confirmar,
      cancelar: () => setPorConfirmar(null),
      error: porConfirmar && errorDelDialogo ? mensajeDeError(errorDelDialogo) : null,
    },
  }
}

type PropsBotones = { producto: ProductoResumen; procesando: boolean; alPedir: (accion: AccionProducto) => void }

/** Los dos botones de cada fila: tienda en línea y estado. */
export function BotonesAccionProducto({ producto, procesando, alPedir }: PropsBotones) {
  const publicacion = accionDePublicacion(producto)
  const estado = accionDeEstado(producto)
  const motivo = motivoParaNoPublicar(producto)

  return (
    <div className="flex justify-end">
      <BotonIcono
        icono={publicacion === 'publicar' ? Globe : GlobeLock}
        etiqueta={
          publicacion === 'publicar'
            ? `Publicar ${producto.nombre} en la tienda en línea${motivo ? ` (${motivo})` : ''}`
            : `Quitar ${producto.nombre} de la tienda en línea`
        }
        disabled={motivo !== null || procesando}
        requiereConexion
        onClick={() => alPedir(publicacion)}
      />
      <BotonIcono
        icono={estado === 'desactivar' ? ToggleRight : ToggleLeft}
        etiqueta={`${estado === 'desactivar' ? 'Desactivar' : 'Activar'} ${producto.nombre}`}
        peligro={estado === 'desactivar'}
        disabled={procesando}
        requiereConexion
        onClick={() => alPedir(estado)}
      />
    </div>
  )
}

type PropsConfirmar = ReturnType<typeof useAccionesProducto>['confirmacion'] & { procesando: boolean }

/** Confirmación de despublicar o desactivar, con lo que pasa en cada caso. */
export function ConfirmarAccionProducto({ solicitud, confirmar, cancelar, error, procesando }: PropsConfirmar) {
  const desactivar = solicitud?.accion === 'desactivar'
  const nombre = solicitud?.producto.nombre ?? ''

  return (
    <DialogoConfirmacion
      abierto={solicitud !== null}
      alCerrar={cancelar}
      titulo={desactivar ? 'Desactivar producto' : 'Quitar de la tienda en línea'}
      textoConfirmar={desactivar ? 'Desactivar' : 'Quitar de la tienda'}
      alConfirmar={confirmar}
      procesando={procesando}
      error={error}
    >
      {desactivar ? (
        <p>
          <strong>{nombre}</strong> dejará de aparecer entre los productos activos
          {solicitud?.producto.publicado ? ' y saldrá de la tienda en línea' : ''}. Puedes activarlo de nuevo cuando quieras; al
          activarlo no se publica solo.
        </p>
      ) : (
        <p>
          <strong>{nombre}</strong> dejará de verse en la tienda en línea. Sigue activo en el panel y puedes volver a publicarlo
          cuando quieras.
        </p>
      )}
    </DialogoConfirmacion>
  )
}
