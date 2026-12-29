import { crearApiCatalogo } from '../catalogo/api.ts'
import type { DatosProveedor } from './esquemas.ts'
import type { ProveedorResumen } from './tipos.ts'

/** Mismos endpoints que las listas del catálogo; todos exigen compras.gestionar. */
export const apiProveedores = crearApiCatalogo<ProveedorResumen, DatosProveedor>('proveedores')
