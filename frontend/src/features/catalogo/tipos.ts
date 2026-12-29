/** Una marca o una categoría (Application/Catalogo/Basicos/Modelos.cs). */
export type ElementoCatalogo = { id: number; nombre: string; activo: boolean }

export type TallaResumen = { id: number; numero: number; activo: boolean }

/** Lo que todo elemento del catálogo tiene en común: se identifica y se activa o desactiva. */
export type ConEstado = { id: number; activo: boolean }
