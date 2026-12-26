import { Boton } from '../../components/ui/Boton.tsx'
import { PieDialogo } from '../../components/ui/Dialogo.tsx'

/** Cancelar y guardar, iguales en los formularios del catálogo. Guardar se bloquea sin conexión. */
export function PieFormulario({ editando, guardando, alCancelar }: { editando: boolean; guardando: boolean; alCancelar: () => void }) {
  return (
    <PieDialogo>
      <Boton variante="secundario" onClick={alCancelar}>
        Cancelar
      </Boton>
      <Boton type="submit" cargando={guardando} requiereConexion>
        {editando ? 'Guardar cambios' : 'Crear'}
      </Boton>
    </PieDialogo>
  )
}
