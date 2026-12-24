import type { ReactNode } from 'react'
import { Aviso } from './Aviso.tsx'
import { Boton } from './Boton.tsx'
import { Dialogo, PieDialogo } from './Dialogo.tsx'

type Props = {
  abierto: boolean
  alCerrar: () => void
  titulo: string
  children: ReactNode
  textoConfirmar: string
  alConfirmar: () => void
  procesando: boolean
  error?: string | null
}

/** Pide confirmación antes de una acción con consecuencias (por ejemplo, desactivar a alguien). */
export function DialogoConfirmacion({ abierto, alCerrar, titulo, children, textoConfirmar, alConfirmar, procesando, error }: Props) {
  return (
    <Dialogo abierto={abierto} alCerrar={alCerrar} titulo={titulo}>
      <div className="flex flex-col gap-4 text-[15px]">
        {error && <Aviso tono="error">{error}</Aviso>}
        <div>{children}</div>
      </div>
      <PieDialogo>
        <Boton variante="secundario" onClick={alCerrar}>
          Cancelar
        </Boton>
        <Boton onClick={alConfirmar} cargando={procesando} requiereConexion>
          {textoConfirmar}
        </Boton>
      </PieDialogo>
    </Dialogo>
  )
}
