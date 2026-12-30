/**
 * Códigos del catálogo fijo de permisos (Zapateria.Domain/Seguridad/Permisos.cs) que usa el panel.
 * Solo sirven para mostrar u ocultar; quien decide es la API. Se agregan aquí al construir cada sección.
 */
export const Permisos = {
  UsuariosGestionar: 'usuarios.gestionar',
  RolesGestionar: 'roles.gestionar',
  ProductosVer: 'productos.ver',
  ProductosGestionar: 'productos.gestionar',
  InventarioVer: 'inventario.ver',
  InventarioAjustar: 'inventario.ajustar',
  InventarioVerCostos: 'inventario.ver_costos',
  InventarioRevisar: 'inventario.revisar',
  ComprasGestionar: 'compras.gestionar',
  ComprasAnular: 'compras.anular',
} as const

export type Permiso = (typeof Permisos)[keyof typeof Permisos]

/** Solo el rol Administrador puede tenerlos (Permisos.ExclusivosDeAdministracion en la API). */
export const EXCLUSIVOS_DE_ADMINISTRACION: readonly string[] = [
  Permisos.UsuariosGestionar,
  Permisos.RolesGestionar,
  Permisos.InventarioRevisar,
]
