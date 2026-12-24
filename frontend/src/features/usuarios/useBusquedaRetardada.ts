import { useEffect, useRef, useState } from 'react'
import { useRetardado } from '../../lib/useRetardado.ts'

/**
 * Texto del buscador: se ve al instante en el campo y se aplica a la consulta cuando la persona deja de escribir.
 * Solo reacciona a lo que se escribe: si la búsqueda cambia por otra vía (botón Atrás), no la pisa.
 */
export function useBusquedaRetardada(actual: string, aplicar: (busqueda: string) => void) {
  const [texto, setTexto] = useState(actual)
  const retardado = useRetardado(texto)
  const aplicarActual = useRef(aplicar)
  const ultimoAplicado = useRef(retardado)

  useEffect(() => {
    aplicarActual.current = aplicar
  })

  useEffect(() => {
    if (retardado === ultimoAplicado.current) return
    ultimoAplicado.current = retardado
    aplicarActual.current(retardado.trim())
  }, [retardado])

  return [texto, setTexto] as const
}
