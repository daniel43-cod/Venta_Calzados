import { ImagePlus } from 'lucide-react'
import { useEffect, useId, useState } from 'react'
import { useController, useFormContext } from 'react-hook-form'
import { Tarjeta } from '../../components/ui/Tarjeta.tsx'
import { IMAGEN_MEGABYTES_MAXIMOS, TIPOS_IMAGEN_PERMITIDOS } from '../../lib/reglas.ts'
import type { DatosNuevoProducto, FormularioNuevoProducto } from './esquemas.ts'

const TIPOS_ACEPTADOS = TIPOS_IMAGEN_PERMITIDOS.join(',')

/** Vista previa local de la foto elegida; la dirección temporal se libera al cambiarla o al salir. */
function useVistaPrevia(archivo: File | null): string | null {
  const [url, setUrl] = useState<string | null>(null)
  useEffect(() => {
    if (!archivo || !(TIPOS_IMAGEN_PERMITIDOS as readonly string[]).includes(archivo.type)) {
      setUrl(null)
      return
    }
    const temporal = URL.createObjectURL(archivo)
    setUrl(temporal)
    return () => URL.revokeObjectURL(temporal)
  }, [archivo])
  return url
}

/** Foto principal del producto nuevo (las demás se agregan después, en el detalle). */
export function FotoPrincipal() {
  const { control } = useFormContext<FormularioNuevoProducto, unknown, DatosNuevoProducto>()
  const {
    field: { value: archivo, onChange, onBlur, ref, name },
    fieldState: { error },
  } = useController({ control, name: 'imagen' })
  const vistaPrevia = useVistaPrevia(archivo)
  const idCampo = useId()
  const idAyuda = `${idCampo}-ayuda`
  const idError = `${idCampo}-error`

  return (
    <Tarjeta titulo="Foto principal" icono={ImagePlus}>
      <label
        htmlFor={idCampo}
        className={`flex aspect-4/3 cursor-pointer lg:aspect-square flex-col items-center justify-center gap-2 overflow-hidden rounded-xl border-2 border-dashed bg-campo text-center focus-within:outline-2 focus-within:outline-offset-2 focus-within:outline-dorado hover:border-dorado ${
          error ? 'border-red-700' : 'border-borde'
        }`}
      >
        {vistaPrevia ? (
          <img src={vistaPrevia} alt="Vista previa de la foto principal" className="size-full object-cover" />
        ) : (
          <>
            <ImagePlus aria-hidden="true" className="size-8 text-dorado-oscuro" strokeWidth={1.6} />
            <span className="text-sm font-semibold text-tinta">Elegir foto</span>
          </>
        )}
        <input
          id={idCampo}
          ref={ref}
          name={name}
          type="file"
          accept={TIPOS_ACEPTADOS}
          aria-invalid={error ? true : undefined}
          aria-describedby={[idAyuda, error && idError].filter(Boolean).join(' ')}
          className="sr-only"
          onBlur={onBlur}
          onChange={(e) => onChange(e.target.files?.[0] ?? null)}
        />
      </label>
      <p id={idAyuda} className="mt-2 text-xs text-gris">
        {archivo ? `${archivo.name}. Elige otra si quieres cambiarla.` : `JPEG, PNG o WebP, hasta ${IMAGEN_MEGABYTES_MAXIMOS} MB.`} Las demás
        fotos se agregan después.
      </p>
      {error?.message && (
        <p id={idError} className="mt-1 text-xs font-semibold text-red-700">
          {error.message}
        </p>
      )}
    </Tarjeta>
  )
}
