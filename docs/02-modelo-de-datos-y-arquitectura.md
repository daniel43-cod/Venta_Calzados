<!-- Copia exportada el 2026-12-21 desde Claude: https://claude.ai/artifact/X6wKrzEcZTsBj9TqNycabf . El original vive allí; si cambia, se vuelve a exportar. -->

# Modelo de datos y arquitectura del sistema de la zapatería

Dec 21, 2026 · @daniel

El sistema es un monolito modular: una sola API en ASP.NET Core con PostgreSQL, y una sola PWA en React que contiene el panel administrativo y la tienda pública. Para 3 usuarios internos y una tienda, separar en microservicios solo añadiría costo y complejidad.

## Decisiones clave

| Tema | Decisión | Por qué |
| --- | --- | --- |
| Estilo | Monolito modular, organizado por módulos de negocio | Un solo despliegue y una sola base de datos; se puede separar después si crece |
| Backend | ASP.NET Core (.NET 10, versión LTS) con arquitectura limpia en 4 proyectos | Separa reglas de negocio de base de datos y servicios externos |
| Acceso a datos | Entity Framework Core con Npgsql y migraciones | Es el estándar en .NET y maneja bien transacciones |
| Base de datos | PostgreSQL, con nombres de tablas en español y snake\_case | Lo que ya dominas; snake\_case evita comillas en SQL |
| Inventario | Libro de movimientos como fuente de verdad, más una tabla de existencias actualizada en la misma transacción | Historial completo y consultas rápidas a la vez |
| Dinero | Montos en quetzales con `numeric(12,2)`, nunca `float` | Evita errores de redondeo |
| Borrado | Lógico (activo/anulado), nunca físico | Auditoría y trazabilidad |
| Frontend | Una PWA en React + TypeScript + Vite, Tailwind y shadcn/ui | Una sola base de código, instalable |
| Archivos | Imágenes en Amazon S3 | Base de datos liviana y respaldos rápidos |
| Integraciones | FEL, pagos con tarjeta y WhatsApp detrás de interfaces | Se cambian o agregan sin tocar el núcleo |

## Arquitectura general

*Diagram: Solo la API toca la base de datos y los servicios externos (arquitectura general · PWA, VPS en AWS y servicios externos)*

PWA en React + TypeScript (un solo proyecto)\
Panel administrativo · personal de la tienda, ruta /admin\
Tienda pública · clientes e invitados, ruta /\
HTTPS, JSON\
VPS en AWS · Docker Compose\
Caddy · HTTPS, sirve la PWA, pasa /api\
API ASP.NET Core · reglas de negocio y permisos · transacciones de inventario\
PostgreSQL · datos, existencias y movimientos\
Amazon S3 · imágenes y respaldos\
WhatsApp (Meta) · comprobantes\
Google · inicio de sesión\
Más adelante · factura FEL · pago con tarjeta

La PWA nunca habla con la base de datos ni con servicios externos: todo pasa por la API. Las integraciones futuras (línea punteada) se conectan a la API detrás de interfaces, sin cambiar el resto.

## Backend en .NET

La solución tiene 4 proyectos, y cada uno solo depende de los que están por encima en la lista. Así las reglas de negocio no conocen ni la base de datos ni WhatsApp.

| Proyecto | Contiene | Depende de |
| --- | --- | --- |
| `Zapateria.Domain` | Entidades, enums, reglas de negocio puras (por ejemplo “no vender bajo costo”) | Nada |
| `Zapateria.Application` | Casos de uso (registrar venta, confirmar compra), DTOs, validaciones con FluentValidation, interfaces como `IFacturacionService`, `INotificacionService`, `IAlmacenamientoArchivos` | Domain |
| `Zapateria.Infrastructure` | EF Core y `DbContext`, migraciones, implementaciones de S3, WhatsApp, Google, envío de correos | Application |
| `Zapateria.Api` | Controladores, autenticación, políticas de permisos, Swagger, configuración | Application e Infrastructure |

Además, un proyecto `Zapateria.Tests` con pruebas unitarias de Domain y Application (xUnit) y pruebas de integración contra PostgreSQL real con Testcontainers.

Patrones y convenciones:

- Dentro de Application, carpetas por módulo: `Usuarios`, `Productos`, `Inventario`, `Compras`, `Ventas`, `Pedidos`, `Ofertas`, `Envios`, `Reportes`.
- Un caso de uso por clase, que abre una transacción cuando toca inventario.
- Errores de negocio con un tipo `Result` en lugar de excepciones, y respuesta HTTP con formato `ProblemDetails`.
- Tareas en segundo plano (envío de WhatsApp, activar y desactivar ofertas, liberar reservas vencidas) con un `BackgroundService` y una tabla de tareas pendientes, sin servicios externos de colas.
- Logs estructurados con Serilog.

## Frontend en React

Una sola aplicación React con dos zonas: `/admin` para el panel interno y `/` para la tienda pública. Comparten componentes y cliente de API, pero cada zona carga su propio código, así el cliente de la tienda no descarga el panel.

| Necesidad | Librería |
| --- | --- |
| Proyecto y compilación | Vite + React + TypeScript |
| Estilos y componentes | Tailwind CSS + shadcn/ui |
| Rutas | React Router |
| Datos del servidor, caché y reintentos | TanStack Query |
| Tablas del panel (filtros, orden, paginación) | TanStack Table |
| Formularios y validación | React Hook Form + Zod |
| Estado del carrito y la sesión | Zustand, guardado en el navegador |
| PWA | vite-plugin-pwa (Workbox) |
| Tipos de la API | Generados desde el Swagger de .NET con openapi-typescript |

Estructura de carpetas: `src/features/<modulo>` (pantallas, componentes y llamadas de cada módulo), `src/components/ui` (shadcn), `src/lib` (cliente HTTP, utilidades) y `src/routes`.

Comportamiento de la PWA:

- Guarda en caché la aplicación y las últimas consultas (productos, existencias, ventas del día).
- Detecta si no hay conexión, muestra un aviso y deshabilita todos los botones que crean o cambian datos.
- Al volver la conexión, recarga los datos; no hay cola de operaciones pendientes.

## Modelo de datos

La pieza central es la variante (producto + talla; no se manejan colores: otro color es otro producto): compras, ventas, pedidos, existencias y movimientos apuntan a ella. Ventas en tienda y en línea usan la misma tabla `ventas`, así los reportes y la futura factura FEL no distinguen canal.

Todas las tablas llevan `id` (bigint autoincremental), `creado_en`, `creado_por`, `actualizado_en` y `actualizado_por`. Las tablas de catálogo llevan además `activo`.

### Usuarios y seguridad

| Tabla | Columnas clave | Relaciones |
| --- | --- | --- |
| `usuarios` | nombre, apellido, telefono (char(8), exactamente 8 dígitos, validado con un CHECK en la base, único), rol\_id, nombre\_usuario (único, de 3 a 30 caracteres: a-z, 0-9, punto y guion bajo; se guarda en minúsculas y se valida con un CHECK), password\_hash (todos obligatorios), activo, intentos\_fallidos, bloqueado\_hasta. No tiene correo: se inicia sesión con nombre de usuario y contraseña | pertenece a un rol |
| `roles` | nombre (único), descripcion (opcional), tipo (superadmin, admin o normal; superadmin y admin son roles de sistema que no se renombran, desactivan ni borran; solo el superadmin puede quitar o devolver permisos al rol admin), activo; un rol inactivo no se puede asignar a usuarios nuevos y no se puede desactivar mientras tenga usuarios activos | tiene muchos permisos |
| `permisos` | codigo (llave, p. ej. `ventas.crear`), modulo, descripcion. Excepción a la regla general: no lleva `id` ni columnas de auditoría, porque la tabla la escribe solo la API al iniciar, copiando el catálogo del código | sembrada desde el código al iniciar |
| `rol_permisos` | rol\_id, permiso\_codigo | une roles y permisos |

### Catálogo

| Tabla | Columnas clave | Relaciones |
| --- | --- | --- |
| `marcas`, `categorias` | nombre | una marca y una categoría por producto |
| `tallas` | número entero (p. ej. 40), único; sin medias tallas ni sistemas EU/US: lo exacto va en las medidas de la variante |  |
| `productos` | nombre, codigo (único, prefijo del SKU), genero (hombre, mujer, unisex, niño, niña), descripcion, precio\_base (precio que se propone a las variantes), peso\_lb (opcional), publicado, publicado\_en | marca, categoría; tiene muchas variantes e imágenes |
| `producto_variantes` | sku (único), codigo\_barras (único, opcional), origen\_codigo\_barras (fabricante, manual o generado), precio (de venta, propio de cada variante), existencia\_minima, largo\_plantilla\_cm, alto\_cm, ancho\_cm (opcionales), descripcion\_medidas (texto libre opcional) | producto, talla; única por producto + talla |
| `producto_imagenes` | s3\_key, orden, es\_principal | producto |

### Inventario

| Tabla | Columnas clave | Relaciones |
| --- | --- | --- |
| `existencias` | cantidad, costo\_promedio (con IVA); cantidad\_reservada se agrega con las reservas (Entrega 7) | una fila por variante, creada en 0 junto con la variante |
| `movimientos_inventario` | tipo (compra, ajuste, anulación; venta y devolución llegan con el punto de venta), cantidad con signo, costo\_unitario, existencia\_despues (pares que quedaron), motivo, creado\_en (fecha) | variante; usuario = `creado_por`, obligatorio; una clave foránea propia por cada documento de origen (`compra_id`, luego `venta_id`…), agregada cuando llega ese documento; nunca se edita ni borra (un trigger de la base lo impide) |
| `revisiones_inventario` y `diferencias_inventario` | automatica (la nocturna, sin usuario) o pedida desde el panel (`creado_por`), tallas\_revisadas; por cada talla que no cuadró: existencia, suma\_movimientos, ultima\_existencia\_despues | variante; una talla a lo sumo una vez por revisión; nunca se borran |

### Proveedores y compras

| Tabla | Columnas clave | Relaciones |
| --- | --- | --- |
| `proveedores` | nombre (obligatorio); nit, telefono (8 dígitos), correo y direccion (opcionales) |  |
| `compras` | numero (secuencia `compras_numero`, único; se muestra C-000001), fecha (date, no posterior a hoy en Guatemala), numero\_documento (opcional, hasta 60), estado (borrador, confirmada, anulada), total (con IVA), confirmada\_en, anulada\_en | proveedor; usuario = `creado_por`; índices en numero, proveedor\_id y fecha |
| `compra_detalles` | cantidad (1 a 9 999), costo\_unitario (> 0, con IVA), subtotal (= cantidad × costo, con `CHECK`) | compra, variante; una sola línea por talla (índice único compra + variante); las de un borrador se borran al quitarlas, porque aún no movieron inventario |

Los movimientos de una compra (al confirmarla y al anularla) guardan `compra_id`; la base lo exige con un `CHECK` para los tipos compra y anulación. Cuando lleguen las ventas anuladas, ese `CHECK` se amplía en su migración.

### Clientes, ventas y pagos

| Tabla | Columnas clave | Relaciones |
| --- | --- | --- |
| `clientes` | nombre, telefono (8 dígitos, se puede repetir), correo, nit (por defecto CF), password\_hash (opcional), google\_sub (opcional), es\_invitado, acepta\_whatsapp, acepta\_whatsapp\_en | un cliente invitado no tiene contraseña ni Google; una venta en tienda a consumidor final no crea cliente (cliente\_id vacío y nit CF) |
| `ventas` | numero, canal (tienda, en\_linea), fecha, estado (completada, anulada), nit, nombre\_facturacion, direccion\_facturacion, subtotal, descuento, iva, total, fel\_serie, fel\_numero, fel\_autorizacion | cliente (opcional), vendedor, pedido (si es en línea) |
| `venta_detalles` | cantidad, precio\_base, precio\_unitario, descuento, costo\_unitario, iva | venta, variante, oferta aplicada |
| `pagos` | metodo (efectivo, contra\_entrega, tarjeta), monto, fecha, referencia | venta |
| `devoluciones` y `devolucion_detalles` | fecha, motivo (obligatorio: talla incorrecta, defecto, producto equivocado, no le gustó, otro), detalle\_motivo (obligatorio si es otro), cantidad, destino (inventario o merma) | venta original, variante, usuario |

### Pedidos en línea y envíos

| Tabla | Columnas clave | Relaciones |
| --- | --- | --- |
| `pedidos` | numero, tipo\_entrega (envio, recoger\_en\_tienda), estado, vence\_en (solo para recoger: 24 horas, sin anticipo), creado\_por\_usuario\_id (vacío si la hizo el cliente), nombre, telefono, direccion (obligatoria solo para envío), peso\_lb, costo\_envio, comision\_cod, seguro, numero\_guia, subtotal, total | cliente, municipio, empresa y zona de envío |
| `pedido_detalles` | cantidad, precio\_unitario | pedido, variante, oferta |
| `pedido_estados` | estado, fecha, nota | pedido, usuario; historial de cambios de estado |
| `departamentos`, `municipios` | nombre | un municipio pertenece a un departamento |
| `empresas_envio` | nombre, comision\_cod\_pct, comision\_cod\_minima, seguro\_pct, limite\_cod | Forza, Cargo Expreso |
| `zonas_envio` | nombre, tarifa\_base, cargo\_libra\_extra, cargo\_servicio\_cod | empresa |
| `municipio_zonas` |  | empresa, municipio, zona; define a qué zona va cada destino |
| `liquidaciones_cod` y `liquidacion_pedidos` | fecha, monto\_depositado, referencia, monto\_cobrado, comision | empresa, pedidos conciliados |

### Ofertas y notificaciones

| Tabla | Columnas clave | Relaciones |
| --- | --- | --- |
| `ofertas` | nombre, tipo (porcentaje, monto), valor, inicio, fin, solo\_en\_linea |  |
| `oferta_alcances` | producto\_id, categoria\_id o marca\_id (uno de los tres) | oferta |
| `notificaciones` | canal (whatsapp), telefono, estado (pendiente, enviada, entregada, fallida), intentos, ultimo\_error, id\_mensaje\_meta | venta o pedido |

## Inventario sin errores de concurrencia

Cada operación que mueve inventario hace tres cosas en una sola transacción de base de datos: inserta el movimiento, actualiza la fila de `existencias` y guarda el documento (venta, compra, ajuste). Si una falla, no se guarda ninguna.

- **Bloqueo por variante.** Antes de cambiar existencias, la transacción bloquea las filas de esas variantes con `SELECT ... FOR UPDATE`, ordenadas por id para evitar bloqueos cruzados. Así dos ventas simultáneas del último par no pueden pasar las dos.
- **Candado en la base de datos.** `existencias` tiene la restricción `CHECK (cantidad >= 0)` (con las reservas pasa a `CHECK (cantidad - cantidad_reservada >= 0)`): aunque el código tuviera un error, PostgreSQL rechaza dejar existencias negativas.
- **Disponible para vender** = `cantidad - cantidad_reservada`. La tienda en línea y el panel muestran ese número.
- **Reservas y pedidos en línea.** Solo las reservas para recoger en tienda suben la cantidad reservada; al recogerlas se convierten en venta, y si pasan 24 horas se liberan solas. Los pedidos con envío no reservan: cuando el cliente los confirma se registran como venta y descuentan la existencia de inmediato. Si el envío se cancela o el cliente no lo recibe, se registra una devolución.
- **Costo promedio ponderado.** Al confirmar una compra: nuevo costo = (cantidad actual × costo actual + cantidad comprada × costo de compra) ÷ (cantidad actual + cantidad comprada). Ventas y ajustes de salida no cambian el promedio; un ajuste de entrada usa el costo promedio actual y tampoco lo cambia. Al anular una compra se revierte: nuevo costo = (cantidad actual × costo actual − cantidad anulada × costo de compra) ÷ (cantidad que queda); si no queda ningún par o el resultado es 0 o menos, el costo promedio se queda como estaba. Cada línea de venta guarda el costo de ese momento para calcular la ganancia.
- **Validación de precio mínimo.** Al vender y al crear una oferta, el sistema compara el precio final contra `costo_promedio` de cada variante y rechaza si queda por debajo.
- **Auditoría.** Un proceso nocturno (2:00, hora de Guatemala; si la API estaba apagada, al arrancar) suma los movimientos de cada variante y los compara con `existencias` y con el `existencia_despues` del último movimiento. Guarda cada revisión en `revisiones_inventario` y las tallas que no cuadran en `diferencias_inventario` (son resultados de una revisión, no un historial de cambios). No corrige nada: el aviso aparece en el Inicio a quien tiene `inventario.revisar` (solo administración), que también puede pedir una revisión en el momento.

## Seguridad y autenticación

Usuarios internos y clientes se autentican por separado: cada grupo tiene su propia tabla y su propio tipo de token, así un token de cliente nunca abre el panel.

- **Tokens.** La API emite un JWT de acceso de 15 minutos y un token de renovación de 7 días guardado en una cookie `HttpOnly`, `Secure` y `SameSite=Strict`. Los tokens de renovación se guardan con hash en la base de datos para poder revocarlos (por ejemplo, al desactivar un usuario).
- **Permisos.** Una clase estática en `Domain` declara todos los permisos como constantes. Al iniciar, la API los inserta en `permisos`; un permiso que aparece por primera vez se asigna también al rol Administrador (no al superadmin, que los tiene todos siempre, ni a los roles normales). Login y refresh son públicos (con límite de peticiones); perfil, cambiar mi contraseña y logout solo exigen sesión iniciada; todo lo demás exige su permiso y se deniega por defecto. Cada endpoint lleva `[Authorize(Policy = Permisos.VentasCrear)]`, y un `AuthorizationHandler` revisa si el rol del usuario tiene ese permiso. Los permisos del rol se guardan en caché unos minutos.
- **Contraseñas.** Hash con `PasswordHasher` de ASP.NET Core Identity (PBKDF2). Mínimo 8 caracteres. Bloqueo de 15 minutos tras 5 intentos fallidos.
- **Restablecimiento por admin.** El admin asigna la nueva contraseña; el usuario puede quedarse con ella o cambiarla cuando quiera. El sistema revoca los tokens del usuario. Un admin no puede restablecer a otro admin ni al superadmin; a los admins solo los gestiona el superadmin. Nadie puede restablecer la contraseña del superadmin desde el panel: si la olvida, el desarrollador la restablece con un comando de la API en el servidor (\`dotnet Zapateria.Api.dll restablecer-superadmin\`). La contraseña nueva se pide por consola con entrada oculta, nunca como argumento. El comando actualiza `actualizado_en` del usuario y deja una línea en el log del servidor (fecha, acción e id del usuario afectado, nunca la contraseña ni otros datos personales); no se crea una tabla de historial.
- **Superadministrador único.** Hay exactamente un usuario con el rol de tipo superadmin (el dueño), garantizado en la base con un índice único parcial sobre los usuarios de ese rol. La API rechaza desactivarlo, cambiarle el rol, asignar el rol superadmin a otro usuario o quitarle permisos. Toda acción sobre usuarios valida jerarquía: solo se gestiona a usuarios de nivel inferior, y nadie da permisos que no tiene. Nadie se desactiva ni se cambia el rol a sí mismo. El usuario superadmin inicial se siembra al arrancar con los datos de configuración (`user-secrets` en desarrollo, variables de entorno en producción).
- **Google.** El frontend usa el botón oficial de Google Identity Services y envía el token a la API. La API lo valida con la librería `Google.Apis.Auth`, busca al cliente por `google_sub` o por correo, y emite el JWT propio.
- **Otros.** HTTPS obligatorio, CORS limitado al dominio propio, límite de peticiones en inicio de sesión y en creación de pedidos de invitados, y secretos fuera del código (variables de entorno o AWS Secrets Manager).

## Infraestructura en AWS y despliegue

Todo corre en un solo VPS de AWS con Docker Compose. Para 3 usuarios internos y el tráfico de una tienda, un servidor con 2 GB de RAM es suficiente para empezar.

| Pieza | Dónde corre |
| --- | --- |
| Caddy (proxy, HTTPS automático con Let’s Encrypt, sirve la PWA) | Contenedor en el VPS |
| API .NET | Contenedor en el VPS |
| PostgreSQL | Contenedor en el VPS, con su volumen de datos |
| Imágenes de productos | Bucket S3 privado, servido mediante URLs firmadas o CloudFront |
| Respaldos | `pg_dump` diario a otro bucket S3, conservando 30 días; restauración probada una vez al mes |
| Secretos | Variables de entorno en el servidor o AWS Secrets Manager, nunca en el repositorio |

Red y accesos: el VPS solo abre los puertos 80 y 443 (Caddy) y el 22 (SSH, limitado a la IP del desarrollador). PostgreSQL no expone el 5432 fuera de la red de Docker; para administrarlo se usa un túnel SSH. La subida de imágenes y respaldos a S3 es siempre de salida por HTTPS, con un rol de IAM asignado al servidor que solo tiene permiso sobre esos buckets.

Despliegue:

1. El código vive en GitHub con dos ramas principales: `main` (producción) y `develop`.
2. Cada pull request ejecuta compilación y pruebas en GitHub Actions.
3. Al fusionar a `main`, GitHub Actions construye las imágenes Docker, las publica y actualiza el VPS por SSH.
4. Las migraciones de EF Core se aplican como paso del despliegue, después de un respaldo automático.

En desarrollo, un `docker-compose.dev.yml` levanta PostgreSQL local, y la API y el frontend corren desde tu editor.

## Decisiones tomadas en la revisión

- [ ] Si el cliente rechaza el paquete o no lo encuentran, el pedido pasa a Devuelto y los pares regresan al inventario al llegar de vuelta a la tienda (decidido).
- [ ] Los números llevan prefijo y correlativo: V-000123 para ventas, P-000045 para pedidos y C-000001 para compras (decidido).
- [x] PostgreSQL va en el mismo VPS, en un contenedor Docker.
- [x] La talla es un número entero, el que trae la caja, sin medias tallas ni sistemas EU/US; las medidas exactas van en la variante (cambió en la Entrega 1).
- [x] El precio de venta es por variante; el precio base del producto solo se propone (Entrega 1).
