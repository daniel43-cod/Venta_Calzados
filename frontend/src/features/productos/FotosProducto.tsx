import { ImagePlus, LoaderCircle, Star, Trash2 } from 'lucide-react'
import { useId, useState, type ChangeEvent, type ReactNode } from 'react'
import { Zapato } from '../../components/iconos.ts'
import { Aviso } from '../../components/ui/Aviso.tsx'
import { BotonIcono } from '../../components/ui/BotonIcono.tsx'
import { DialogoConfirmacion } from '../../components/ui/DialogoConfirmacion.tsx'
import { Tarjeta } from '../../components/ui/Tarjeta.tsx'
import { mensajeDeError } from '../../lib/api.ts'
import { useEnLinea } from '../../lib/conexion.ts'
import { notificar } from '../../lib/notificaciones.ts'
import { IMAGEN_MEGABYTES_MAXIMOS, IMAGENES_POR_PRODUCTO_MAXIMAS, TIPOS_IMAGEN_PERMITIDOS } from '../../lib/reglas.ts'
import { useAgregarImagen, useMarcarImagenPrincipal, useQuitarImagen } from './api.ts'
import { problemaDeImagen } from './esquemas.ts'
import type { ImagenDetalle, ProductoDetalle } from './tipos.ts'

const TIPOS_ACEPTADOS = TIPOS_IMAGEN_PERMITIDOS.join(',')

type Props = { producto: ProductoDetalle; puedeGestionar: boolean }

/**
 * Fotos del producto: siempre al menos una (la API no deja quitar la última) y hasta 10. La principal es la que se ve
 * en las listas y en la tienda. Cada cambio se guarda al momento, sin el botón Guardar de los datos generales.
 */
export function FotosProducto({ producto, puedeGestionar }: Props) {
  const agregar = useAgregarImagen(producto.id)
  const principal = useMarcarImagenPrincipal(producto.id)
  const quitar = useQuitarImagen(producto.id)
  const [error, setError] = useState<string | null>(null)
  const [porQuitar, setPorQuitar] = useState<ImagenDetalle | null>(null)
  const imagenes = [...producto.imagenes].sort((a, b) => a.orden - b.orden)
  const ocupado = agregar.isPending || principal.isPending || quitar.isPending
  const hayLugar = imagenes.length < IMAGENES_POR_PRODUCTO_MAXIMAS

  /** Ejecuta un cambio y avisa; el error queda en la tarjeta. */
  const hacer = async (cambio: () => Promise<unknown>, hecho: string) => {
    setError(null)
    try {
      await cambio()
      notificar(hecho)
    } catch (fallo) {
      setError(mensajeDeError(fallo))
    }
  }

  const subir = (archivo: File) => {
    const problema = problemaDeImagen(archivo)
    if (problema) {
      setError(problema)
      return
    }
    void hacer(() => agregar.mutateAsync(archivo), 'Foto agregada.')
  }

  const confirmarQuitar = () => {
    if (!porQuitar) return
    quitar.mutateAsync(porQuitar.id).then(
      () => {
        setPorQuitar(null)
        notificar('Foto quitada.')
      },
      () => undefined, // el error queda en la mutación y se muestra en el diálogo
    )
  }

  return (
    <Tarjeta
      titulo="Fotos"
      icono={ImagePlus}
      acciones={
        <span className="text-xs text-gris tabular-nums">
          {imagenes.length} de {IMAGENES_POR_PRODUCTO_MAXIMAS}
        </span>
      }
    >
      <div className="flex flex-col gap-3">
        {error && <Aviso tono="error">{error}</Aviso>}
        <ul className="grid grid-cols-[repeat(auto-fill,minmax(96px,1fr))] gap-3">
          {imagenes.map((imagen, i) => (
            <FotoDelProducto
              key={imagen.id}
              imagen={imagen}
              descripcion={`Foto ${i + 1} de ${producto.nombre}`}
              acciones={
                puedeGestionar && (
                  <>
                    <BotonIcono
                      icono={Star}
                      etiqueta={imagen.esPrincipal ? 'Es la foto principal' : `Hacer principal la foto ${i + 1}`}
                      disabled={imagen.esPrincipal || ocupado}
                      requiereConexion
                      onClick={() => void hacer(() => principal.mutateAsync(imagen.id), 'Foto principal cambiada.')}
                    />
                    <BotonIcono
                      icono={Trash2}
                      etiqueta={imagenes.length === 1 ? 'No se puede quitar la única foto' : `Quitar la foto ${i + 1}`}
                      peligro
                      disabled={imagenes.length === 1 || ocupado}
                      requiereConexion
                      onClick={() => {
                        quitar.reset()
                        setPorQuitar(imagen)
                      }}
                    />
                  </>
                )
              }
            />
          ))}
          {puedeGestionar && hayLugar && (
            <li>
              <SubirFoto subiendo={agregar.isPending} deshabilitado={ocupado} alElegir={subir} />
            </li>
          )}
        </ul>
        {puedeGestionar && (
          <p className="text-xs text-gris">
            JPEG, PNG o WebP, hasta {IMAGEN_MEGABYTES_MAXIMOS} MB. La principal es la que se ve en las listas y en la tienda en línea.
          </p>
        )}
      </div>

      <DialogoConfirmacion
        abierto={porQuitar !== null}
        alCerrar={() => setPorQuitar(null)}
        titulo="Quitar foto"
        textoConfirmar="Quitar foto"
        alConfirmar={confirmarQuitar}
        procesando={quitar.isPending}
        error={quitar.error ? mensajeDeError(quitar.error) : null}
      >
        <p>
          La foto deja de verse en el panel y en la tienda en línea.
          {porQuitar?.esPrincipal && ' Como es la principal, la siguiente foto pasa a ser la principal.'}
        </p>
      </DialogoConfirmacion>
    </Tarjeta>
  )
}

type PropsFoto = { imagen: ImagenDetalle; descripcion: string; acciones: ReactNode }

/** Miniatura que abre la foto grande en otra pestaña. Si la URL firmada venció, muestra el zapato (recargar la renueva). */
function FotoDelProducto({ imagen, descripcion, acciones }: PropsFoto) {
  // Se recuerda qué URL falló: si llega otra (al recargar, firmada de nuevo), se vuelve a intentar.
  const [urlFallida, setUrlFallida] = useState<string | null>(null)
  const fallo = urlFallida === imagen.miniaturaUrl

  return (
    <li className="flex flex-col gap-1">
      <a
        href={imagen.grandeUrl}
        target="_blank"
        rel="noopener noreferrer"
        className="relative block aspect-square overflow-hidden rounded-xl border border-borde-suave bg-hueso focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-dorado"
      >
        {fallo ? (
          <span className="flex size-full items-center justify-center bg-linear-135 from-[#2B2622] to-cafe text-[#E3C27F]">
            <Zapato aria-hidden="true" className="size-9" strokeWidth={1.4} />
            <span className="sr-only">{descripcion} (no se pudo cargar; recarga la página)</span>
          </span>
        ) : (
          <img
            src={imagen.miniaturaUrl}
            alt={`${descripcion}, abrir en grande`}
            loading="lazy"
            decoding="async"
            onError={() => setUrlFallida(imagen.miniaturaUrl)}
            className="size-full object-cover"
          />
        )}
        {imagen.esPrincipal && (
          <span className="absolute bottom-1.5 left-1.5 rounded-md bg-dorado px-1.5 py-0.5 text-[11px] font-bold text-tinta">Principal</span>
        )}
      </a>
      {acciones && <div className="flex justify-center">{acciones}</div>}
    </li>
  )
}

type PropsSubir = { subiendo: boolean; deshabilitado: boolean; alElegir: (archivo: File) => void }

/** Cuadro punteado del boceto para elegir una foto; se sube en cuanto se elige. */
function SubirFoto({ subiendo, deshabilitado, alElegir }: PropsSubir) {
  const idCampo = useId()
  const enLinea = useEnLinea()
  const bloqueado = deshabilitado || !enLinea

  const elegir = (evento: ChangeEvent<HTMLInputElement>) => {
    const archivo = evento.target.files?.[0]
    evento.target.value = '' // así se puede volver a elegir el mismo archivo si falló
    if (archivo) alElegir(archivo)
  }

  return (
    <label
      htmlFor={idCampo}
      title={enLinea ? undefined : 'Sin conexión: no se pueden guardar cambios'}
      className={`flex aspect-square flex-col items-center justify-center gap-1 rounded-xl border-[1.5px] border-dashed border-[#C9A86A] bg-[#FBF7EF] text-center text-xs font-semibold text-dorado-oscuro focus-within:outline-2 focus-within:outline-offset-2 focus-within:outline-dorado ${
        bloqueado ? 'cursor-not-allowed opacity-55' : 'cursor-pointer hover:bg-crema'
      }`}
    >
      {subiendo ? <LoaderCircle aria-hidden="true" className="size-5 animate-spin" /> : <ImagePlus aria-hidden="true" className="size-5" />}
      {subiendo ? 'Subiendo…' : 'Subir foto'}
      <input id={idCampo} type="file" accept={TIPOS_ACEPTADOS} disabled={bloqueado} className="sr-only" onChange={elegir} />
    </label>
  )
}
