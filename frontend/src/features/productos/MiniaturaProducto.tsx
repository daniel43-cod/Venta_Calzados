import { useState } from 'react'
import { Zapato } from '../../components/iconos.ts'

/** 40 px con esquinas de 12 en las listas (boceto del punto de venta); 56 px con esquinas de 14 en el detalle. */
const TAMANOS = {
  lista: { caja: 'size-10 rounded-xl', icono: 'size-5.5', pixeles: 40 },
  encabezado: { caja: 'size-14 rounded-[14px]', icono: 'size-7.5', pixeles: 56 },
} as const

type Props = { url: string | null; tamano?: keyof typeof TAMANOS }

/**
 * Foto principal del producto. Es decorativa: el nombre del producto siempre va al lado. Sin foto, o si la URL
 * firmada ya venció, se ve el fondo del boceto con el zapato.
 */
export function MiniaturaProducto({ url, tamano = 'lista' }: Props) {
  // Se recuerda qué URL falló: si llega otra (al recargar, firmada de nuevo), se vuelve a intentar.
  const [urlFallida, setUrlFallida] = useState<string | null>(null)
  const { caja, icono, pixeles } = TAMANOS[tamano]

  if (!url || url === urlFallida) {
    return (
      <span aria-hidden="true" className={`flex shrink-0 items-center justify-center bg-linear-135 from-[#2B2622] to-cafe text-[#E3C27F] ${caja}`}>
        <Zapato className={icono} strokeWidth={1.7} />
      </span>
    )
  }

  return (
    <img
      src={url}
      alt=""
      width={pixeles}
      height={pixeles}
      loading="lazy"
      decoding="async"
      onError={() => setUrlFallida(url)}
      className={`shrink-0 border border-borde-suave bg-hueso object-cover ${caja}`}
    />
  )
}
