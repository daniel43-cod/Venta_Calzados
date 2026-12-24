import { Lock } from 'lucide-react'
import { useEffect, useId, useRef } from 'react'
import { EXCLUSIVOS_DE_ADMINISTRACION } from '../sesion/permisos.ts'
import type { PerfilUsuario, TipoRol } from '../sesion/tipos.ts'
import type { ModuloDePermisos } from './tipos.ts'

type Props = {
  modulos: ModuloDePermisos[]
  seleccionados: string[]
  alCambiar: (permisos: string[]) => void
  tipoRol: TipoRol
  actor: PerfilUsuario
}

/**
 * Por qué no se puede marcar o desmarcar un permiso (las mismas reglas que Rol.AsignarPermisos en la API):
 * los de administración solo van en el rol Administrador, y nadie da ni quita un permiso que no tiene.
 */
export function motivoDeBloqueo(codigo: string, tipoRol: TipoRol, actor: PerfilUsuario): string | null {
  if (tipoRol === 'normal' && EXCLUSIVOS_DE_ADMINISTRACION.includes(codigo)) {
    return 'Solo el rol Administrador puede tenerlo.'
  }
  if (!actor.permisos.includes(codigo)) {
    return 'No puedes dar ni quitar un permiso que tú no tienes.'
  }
  return null
}

/** Permisos agrupados por módulo, con casilla para marcar todo el módulo. */
export function MatrizPermisos({ modulos, seleccionados, alCambiar, tipoRol, actor }: Props) {
  const total = modulos.reduce((suma, m) => suma + m.permisos.length, 0)

  const alternar = (codigos: string[], marcar: boolean) => {
    const conjunto = new Set(seleccionados)
    for (const codigo of codigos) {
      if (marcar) conjunto.add(codigo)
      else conjunto.delete(codigo)
    }
    alCambiar([...conjunto])
  }

  return (
    <fieldset className="flex flex-col gap-3">
      <legend className="mb-2 flex w-full items-baseline justify-between text-[13px] font-semibold">
        Permisos
        <span className="font-normal text-gris">
          {seleccionados.length} de {total} marcados
        </span>
      </legend>
      <div className="grid gap-3 md:grid-cols-2">
        {modulos.map((modulo) => (
          <Modulo key={modulo.modulo} modulo={modulo} seleccionados={seleccionados} alternar={alternar} tipoRol={tipoRol} actor={actor} />
        ))}
      </div>
    </fieldset>
  )
}

type PropsModulo = Omit<Props, 'modulos' | 'alCambiar'> & {
  modulo: ModuloDePermisos
  alternar: (codigos: string[], marcar: boolean) => void
}

function Modulo({ modulo, seleccionados, alternar, tipoRol, actor }: PropsModulo) {
  const idModulo = useId()
  const casillaModulo = useRef<HTMLInputElement>(null)
  const libres = modulo.permisos.filter((p) => motivoDeBloqueo(p.codigo, tipoRol, actor) === null).map((p) => p.codigo)
  const marcadosLibres = libres.filter((codigo) => seleccionados.includes(codigo)).length
  const todos = libres.length > 0 && marcadosLibres === libres.length
  const algunos = marcadosLibres > 0 && !todos

  useEffect(() => {
    if (casillaModulo.current) casillaModulo.current.indeterminate = algunos
  }, [algunos])

  return (
    <div role="group" aria-labelledby={idModulo} className="rounded-xl border border-borde-suave bg-campo">
      <label className="flex min-h-11 cursor-pointer items-center gap-3 border-b border-borde-suave px-3.5 has-disabled:cursor-not-allowed">
        <input
          ref={casillaModulo}
          type="checkbox"
          checked={todos}
          disabled={libres.length === 0}
          onChange={(evento) => alternar(libres, evento.target.checked)}
          aria-label={`Marcar todos los permisos de ${modulo.modulo}`}
          className="size-4.5 cursor-pointer accent-dorado disabled:cursor-not-allowed"
        />
        <span id={idModulo} className="font-serif text-[15px] font-semibold">
          {modulo.modulo}
        </span>
      </label>
      <ul className="flex flex-col py-1">
        {modulo.permisos.map((permiso) => {
          const motivo = motivoDeBloqueo(permiso.codigo, tipoRol, actor)
          return (
            <li key={permiso.codigo}>
              <label className={`flex min-h-11 items-start gap-3 px-3.5 py-2 ${motivo ? 'cursor-not-allowed' : 'cursor-pointer hover:bg-white'}`}>
                <input
                  type="checkbox"
                  checked={seleccionados.includes(permiso.codigo)}
                  disabled={motivo !== null}
                  onChange={(evento) => alternar([permiso.codigo], evento.target.checked)}
                  className="mt-0.5 size-4.5 shrink-0 cursor-pointer accent-dorado disabled:cursor-not-allowed"
                />
                <span className="min-w-0 text-sm">
                  <span className={motivo ? 'text-gris' : ''}>{permiso.descripcion}</span>
                  {motivo && (
                    <span className="mt-0.5 flex items-center gap-1 text-xs text-gris">
                      <Lock aria-hidden="true" className="size-3" />
                      {motivo}
                    </span>
                  )}
                </span>
              </label>
            </li>
          )
        })}
      </ul>
    </div>
  )
}
