import { useState } from 'react'
import { Zapato } from '../../components/iconos.ts'

/**
 * Foto principal en 40 × 40 con esquinas de 12 px, como en el boceto del punto de venta. Es decorativa: el nombre del
 * producto siempre va al lado. Sin foto, o si la URL firmada ya venció, se ve el fondo del boceto con el zapato.
 */
export function MiniaturaProducto({ url }: { url: string | null }) {
  const [fallo, setFallo] = useState(false)

  if (!url || fallo) {
    return (
      <span
        aria-hidden="true"
        className="flex size-10 shrink-0 items-center justify-center rounded-xl bg-linear-135 from-[#2B2622] to-cafe text-[#E3C27F]"
      >
        <Zapato className="size-5.5" strokeWidth={1.7} />
      </span>
    )
  }

  return (
    <img
      src={url}
      alt=""
      width={40}
      height={40}
      loading="lazy"
      decoding="async"
      onError={() => setFallo(true)}
      className="size-10 shrink-0 rounded-xl border border-borde-suave bg-hueso object-cover"
    />
  )
}
