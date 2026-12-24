import { useEffect, useState } from 'react'

const RETARDO_POR_DEFECTO_MS = 300

/** Devuelve el valor cuando deja de cambiar por un momento (para no consultar en cada tecla). */
export function useRetardado<T>(valor: T, retardoMs = RETARDO_POR_DEFECTO_MS): T {
  const [retardado, setRetardado] = useState(valor)
  useEffect(() => {
    const temporizador = setTimeout(() => setRetardado(valor), retardoMs)
    return () => clearTimeout(temporizador)
  }, [valor, retardoMs])
  return retardado
}
