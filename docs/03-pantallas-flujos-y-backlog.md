<!-- Copia exportada el 2026-12-21 desde Claude: https://claude.ai/artifact/L4wN3qFdDBKuF85SDWcrjB . El original vive allí; si cambia, se vuelve a exportar. -->

# Pantallas, flujos y backlog del sistema de la zapatería

Dec 21, 2026 · @daniel

El sistema tiene 13 secciones en el panel administrativo y 7 en la tienda pública. La fase 1 construye solo el panel; la fase 2 agrega la tienda, los pedidos y las ofertas.

## Mapa de pantallas

### Panel administrativo (`/admin`)

| Sección | Pestañas dentro de la sección | Qué se hace ahí | Permiso | Fase |
| --- | --- | --- | --- | --- |
| Iniciar sesión |  | Nombre de usuario y contraseña | Ninguno | 1 |
| Inicio |  | Ventas del día, existencias bajas, pedidos y reservas pendientes | Cualquier usuario | 1 |
| Usuarios | Usuarios · Roles | Crear, editar, activar o desactivar usuarios y restablecer contraseñas; crear roles, activarlos o desactivarlos y marcar sus permisos | usuarios.gestionar, roles.gestionar | 1 |
| Mi cuenta |  | Ver datos y cambiar la propia contraseña | Cualquier usuario | 1 |
| Productos | Productos · Marcas · Categorías · Tallas | Lista con filtros, publicar o despublicar; al abrir un producto se ve su detalle en la misma sección: datos generales, imágenes, variantes por talla con medidas, códigos de barras y etiquetas | productos.ver, productos.gestionar | 1 |
| Inventario |  | Existencias por variante, alertas de mínimo, historial de movimientos, ajustes | inventario.ver, inventario.ajustar | 1 |
| Compras | Compras · Proveedores | Nueva compra con escaneo o búsqueda, confirmar, anular; crear y editar proveedores | compras.gestionar | 1 |
| Punto de venta |  | Escanear o buscar, carrito, NIT o CF, cobrar en efectivo, comprobante | ventas.crear | 1 |
| Ventas |  | Lista, detalle, anular, registrar devolución con motivo | ventas.ver, ventas.anular | 1 |
| Reportes |  | Ventas por periodo y vendedor, más y menos vendidos, valor del inventario | reportes.ver | 1 |
| Pedidos y reservas |  | Lista por estado, cambiar estado, guía de envío, convertir reserva en venta, crear reserva | pedidos.gestionar, reservas.crear | 2 |
| Envíos |  | Empresas, zonas, tarifas, municipios por zona, conciliar depósitos contra entrega | envios.gestionar | 2 |
| Ofertas |  | Crear con fechas y alcance, ver activas y programadas | ofertas.gestionar | 2 |

### Tienda pública (`/`)

| Pantalla | Qué se hace ahí | Fase |
| --- | --- | --- |
| Inicio | Ofertas vigentes, novedades, categorías | 2 |
| Catálogo | Filtros por talla, marca, categoría y precio | 2 |
| Producto | Fotos, tallas disponibles y agotadas, medidas, precio y oferta | 2 |
| Carrito | Revisar productos, elegir envío o recoger en tienda | 2 |
| Datos y confirmación | Datos del cliente, costo de envío calculado, aceptar WhatsApp, botón Confirmar pedido | 2 |
| Entrar o crear cuenta | Correo y contraseña o Google; también se puede seguir como invitado | 2 |
| Mis pedidos | Estado de pedidos y reservas (con cuenta, o con número de pedido y teléfono) | 2 |

El menú lateral muestra solo las secciones ya construidas, filtradas por los permisos del usuario; cada sección entra al menú en la entrega que la construye.

Todas las pantallas del panel muestran el aviso de sin conexión y bloquean los botones de guardar cuando no hay internet.

## Flujos principales

### Venta en tienda

1. El vendedor abre Punto de venta y escanea el código de barras o busca por nombre o SKU. Si el código lo comparten varias tallas del producto, elige la talla que vende.
2. Elige la talla si buscó por nombre; el sistema muestra existencia disponible y precio con oferta aplicada.
3. Repite por cada par. El sistema rechaza agregar más pares de los disponibles.
4. Deja CF o escribe NIT y nombre; opcionalmente el teléfono para enviar el comprobante por WhatsApp.
5. Ingresa el efectivo recibido; el sistema calcula el vuelto.
6. Al cobrar, en una transacción: valida precio no menor al costo, crea la venta V-000123, descuenta existencia y registra el pago.
7. Muestra el comprobante para imprimir y, si hay teléfono, lo envía por WhatsApp en segundo plano.

### Compra a proveedor

1. El bodeguero o admin crea una compra en borrador: proveedor, fecha y número de documento del proveedor.
2. Agrega líneas escaneando o buscando variantes; si el producto no existe, lo crea desde ahí sin perder la compra.
3. Ingresa cantidad y costo unitario de cada línea.
4. Al confirmar: suma existencias, recalcula el costo promedio y registra los movimientos.
5. Opcional: imprime etiquetas de código de barras para los pares que no traían.

### Pedido con envío (fase 2)

1. El cliente agrega pares al carrito y elige “Envío a domicilio”.
2. Llena nombre, teléfono, departamento, municipio y dirección; entra con cuenta, con Google o como invitado.
3. El sistema calcula el envío según municipio, empresa y peso, y muestra el total a pagar contra entrega.
4. El cliente presiona Confirmar pedido: se crea la venta y el pedido P-000045 en estado Vendido, y se descuenta la existencia.
5. El personal lo marca Preparado, registra la guía y lo marca Enviado.
6. Al entregarse, se marca Entregado y pagado. Si no lo recibe, pasa a Devuelto y los pares vuelven al inventario cuando regresan.
7. Cuando la empresa de envíos deposita, el admin concilia el depósito contra los pedidos cobrados.

### Reserva para recoger en tienda (fase 2)

1. El cliente (desde la tienda) o el personal (desde el panel) crea la reserva con nombre y teléfono; máximo 2 activas por teléfono.
2. Los pares quedan apartados 24 horas y el cliente recibe el número de reserva.
3. Cuando llega, el vendedor busca la reserva por número o teléfono y la abre en Punto de venta.
4. Cobra lo que el cliente se lleva; lo que no se lleva se libera.
5. Si pasan 24 horas sin que llegue, un proceso automático la vence y libera los pares.

## Estilo visual

Los bocetos aprobados están en el [lienzo de bocetos](https://claude.ai/artifact/MNGtFNRwVvvePxcwSt823M): punto de venta, detalle de producto, página de producto y confirmar pedido. Los de detalle de producto y página de producto muestran colores: esa parte ya no aplica (cada color es otro producto); el resto del diseño sigue vigente.

| Uso | Color | Hex |
| --- | --- | --- |
| Primario: botones, textos | Negro cálido | `#1A1714` |
| Menú lateral | Negro cálido, con costura punteada dorada | `#1A1714` |
| Secundario | Café oscuro | `#4A3426` |
| Acento: ofertas, botón Cobrar, selección | Dorado | `#B8862B` |
| Texto dorado sobre claro | Dorado oscuro | `#8A6116` |
| Fondo | Blanco (campos de formulario en hueso #FBF9F5) | `#FFFFFF` |
| Bordes y texto secundario | Grises cálidos | `#E5E0D8`, `#6B645C` |

Tipografía: Fraunces (serif) para títulos y marca, Inter para el resto. Detalle de identidad: costura punteada dorada en el menú lateral y dentro de la tarjeta del total. El dorado se usa con moderación.

Tarjetas: esquinas de 16 px, sombra suave y borde casi invisible (`#EFEAE2`); cada título de tarjeta lleva un ícono dorado en un círculo crema. Los productos se muestran siempre con su foto en miniatura. Los estados usan pastillas de color: verde para existencia y vuelto, ámbar para bajo mínimo, rojo para agotado. El botón principal (Cobrar) es dorado con relieve.

## Backlog por entregas

Con un solo desarrollador a 30 horas por semana, el proyecto toma unas 23 semanas (unos 5.5 meses): 13 para la fase 1 y 10 para la fase 2. Equivale a unas 680 horas de trabajo. La columna Semanas está calculada a 40 horas; multiplicar por 1.33 da las semanas reales a 30 horas. No hay fecha límite del cliente. Cada entrega termina con algo que funciona de punta a punta y se puede mostrar al cliente. Las semanas son una estimación inicial y se ajustan al terminar la primera entrega.

| # | Entrega | Incluye | Semanas | Fase |
| --- | --- | --- | --- | --- |
| 0 | Base del proyecto | Repositorio, solución .NET en 4 proyectos, PWA con Vite, Docker, GitHub Actions, inicio de sesión, usuarios, roles y permisos | 2 | 1 |
| 1 | Catálogo | Marcas, categorías, tallas, productos, variantes con medidas, imágenes en S3, códigos de barras y etiquetas | 2 | 1 |
| 2 | Inventario y compras | Existencias, movimientos, ajustes con permiso, alertas de mínimo, proveedores, compras con costo promedio (lo que ya está en la tienda entra como la primera compra) | 2 | 1 |
| 3 | Punto de venta | Venta en efectivo, CF o NIT, precio mínimo, comprobante, anulaciones, devoluciones con motivo y plazo de 24 horas, fila de más vendidos para agregar con un clic, botones de billetes rápidos (Exacto, Q800, Q900, Q1000) | 2 | 1 |
| 4 | Salida a producción | Pantalla de inicio, reportes, modo sin conexión de solo lectura, VPS en AWS, respaldos a S3, carga del inventario real y capacitación | 1.5 | 1 |
| 5 | Tienda pública | Catálogo, filtros, página de producto, carrito, cuentas de cliente, Google, compra como invitado | 2.5 | 2 |
| 6 | Pedidos con envío | Confirmar pedido como venta, estados, tarifas por zona y municipio, guías, devueltos, conciliación de depósitos | 2 | 2 |
| 7 | Reservas | Reservas desde tienda y panel, vencimiento a las 24 horas, límite por teléfono, convertir en venta | 1 | 2 |
| 8 | Ofertas | Ofertas por producto, categoría o marca, fechas, validación contra costo, precio tachado en tienda | 1 | 2 |
| 9 | Comprobante por WhatsApp | Cuenta de WhatsApp Business, plantilla aprobada por Meta, imagen del comprobante, reintentos | 1 | 2 |

La fase 1 puede usarse en la tienda en cuanto termina la entrega 4, sin esperar la fase 2. La entrega 9 depende de que Meta apruebe la plantilla, así que conviene iniciar ese trámite durante la entrega 6.

## Supuestos de planificación

- Daniel trabaja solo, unas 30 horas por semana.
- No hay fecha límite del cliente.
- Antes de programar se hacen bocetos de las pantallas clave, y todo queda documentado.
