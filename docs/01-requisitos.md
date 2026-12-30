<!-- Copia exportada el 2026-12-21 desde Claude: https://claude.ai/artifact/TFcLUvhejJq2LfAVY3Ji9V . El original vive allí; si cambia, se vuelve a exportar. -->

# Requisitos del sistema web de la zapatería

Dec 21, 2026 · @daniel

## Contexto y objetivos

La zapatería Calzados Ceniza, con una sola tienda, no lleva registro del calzado que compra y vende, así que no sabe con certeza qué tiene en existencia ni cuánto vende. El sistema web resuelve eso primero y después abre un canal de venta en línea con envío a todo el país.

Objetivos medibles:

- Saber en todo momento las existencias de cada modelo por talla.
- Registrar el 100% de las compras a proveedores y de las ventas, en tienda y en línea.
- Controlar quién hace qué en el sistema mediante usuarios y roles.
- Vender en línea con envío nacional y pago contra entrega.
- Publicar ofertas por temporada sin modificar el precio base del producto.
- Dejar el sistema listo para integrar factura electrónica (FEL) y pagos con tarjeta más adelante, sin rehacer el diseño.

## Alcance por fases

El sistema se entrega en dos fases: primero el control interno, porque la tienda en línea depende de un inventario confiable.

| Fase | Módulos | Resultado al terminar |
| --- | --- | --- |
| 1. Control interno | Usuarios y roles, catálogo de productos, inventario, proveedores y compras, ventas en tienda, reportes básicos | La tienda registra todo lo que entra y sale y conoce sus existencias reales |
| 2. Venta en línea | Catálogo público, carrito, registro de clientes, pedidos con envío nacional, pago contra entrega, ofertas | Los clientes compran desde la web y el pedido descuenta del mismo inventario |
| Futuro (preparado, no construido) | Factura electrónica FEL, pago con tarjeta, varias sucursales | Se integran sin cambiar el modelo de datos base |

Fuera de alcance por ahora: aplicación móvil nativa (la PWA cubre ese uso), avisos de reabastecimiento de productos agotados, programa de puntos o lealtad, y conexión con sistemas contables.

## Roles y permisos

Se proponen cuatro roles, más el Superadministrador que se describe abajo. Los permisos son un catálogo fijo definido en el código, porque cada uno protege un endpoint concreto. Lo que el administrador puede hacer desde el panel es crear roles y marcar qué permisos del catálogo tiene cada rol, sin programar. Un permiso nuevo solo aparece cuando se programa una función nueva.

| Permiso | Administrador | Vendedor | Bodeguero | Cliente en línea |
| --- | --- | --- | --- | --- |
| Gestionar usuarios y roles | Sí | No | No | No |
| Crear, editar y publicar productos; fijar precios | Sí | No | No | No |
| Crear y gestionar ofertas | Sí | No | No | No |
| Registrar compras a proveedores | Sí | No | Sí | No |
| Anular compras confirmadas (`compras.anular`; saca sus pares del inventario) | Sí | No | Solo si el administrador le asigna el permiso | No |
| Ajustar inventario (conteos, mermas) | Sí | No | Solo si el administrador le asigna el permiso | No |
| Ver el costo promedio de cada talla (`inventario.ver_costos`) | Sí | No | Solo si el administrador le asigna el permiso | No |
| Ver la revisión nocturna del inventario y pedir una revisión (`inventario.revisar`) | Sí | No | No | No |
| Registrar ventas en tienda | Sí | Sí | No | No |
| Gestionar pedidos en línea y envíos | Sí | Sí | Sí | No |
| Ver reportes | Sí | Solo sus ventas | Solo inventario | No |
| Comprar en la tienda en línea | No | No | No | Sí |

El rol Bodeguero es opcional: si una misma persona hace todo, basta con Administrador y Vendedor.

Al instalar el sistema se crean los roles Vendedor (`productos.ver`, `inventario.ver`, `ventas.crear`, `ventas.ver`, `pedidos.gestionar`, `reservas.crear`) y Bodeguero (`productos.ver`, `inventario.ver`, `compras.gestionar`, `pedidos.gestionar`). Son roles normales: después se pueden editar desde el panel. Los reportes limitados ("solo sus ventas", "solo inventario") se definen en la entrega de reportes.

En el panel, los permisos se agrupan por módulo: Seguridad, Catálogo, Inventario, Compras, Ventas, Reportes, Pedidos, Reservas, Envíos y Ofertas.

**Superadministrador.** Encima del Administrador hay un rol de sistema para el dueño de la zapatería, con estas reglas:

- Hay **un solo** superadministrador, y es el dueño de la zapatería. Se crea al instalar el sistema con los datos de la configuración del servidor (en desarrollo, user-secrets; nunca la contraseña en el repositorio). El superadministrador crea desde el panel la cuenta de Administrador con la que el desarrollador da soporte.
- El rol es fijo: no se puede editar, desactivar, borrar ni asignar a otro usuario desde el panel, y siempre tiene todos los permisos, también los que se agreguen en el futuro.
- Al usuario superadministrador nadie lo puede desactivar, cambiar de rol ni cambiarle la contraseña; solo él cambia la suya.
- Solo el superadministrador puede crear, editar, desactivar y restablecer la contraseña de los administradores, y asignar el rol Administrador.
- El rol Administrador también es de sistema (no se renombra, desactiva ni borra). Por defecto tiene todos los permisos, pero el superadministrador puede quitarle o devolverle permisos. Cuando una entrega futura agrega un permiso nuevo, el rol Administrador lo recibe automáticamente la primera vez que aparece; los permisos que el superadministrador le quitó siguen quitados; nadie más puede cambiar los permisos de ese rol.
- Los permisos `usuarios.gestionar`, `roles.gestionar` e `inventario.revisar` solo pueden estar en el rol Administrador (el superadministrador los tiene siempre); ningún rol normal puede recibirlos. Un administrador no crea administradores: gestiona a los usuarios de roles normales y los permisos de los roles normales.
- Un administrador gestiona al resto de usuarios, pero no puede tocar a otros administradores ni al superadministrador, ni dar a un rol permisos que él mismo no tiene. En la lista de usuarios, los usuarios que alguien no puede gestionar no se le muestran.
- Nadie puede desactivarse ni cambiarse el rol a sí mismo. Cada usuario puede editar sus propios datos (nombre, apellido y teléfono); su nombre de usuario solo lo cambia quien lo gestiona, y su propia contraseña solo se cambia desde Mi cuenta, escribiendo la actual.
- Si el superadministrador olvida su contraseña, se restablece con un comando en el servidor que solo puede ejecutar el desarrollador, así el sistema nunca queda sin dueño.

## Módulos y requisitos funcionales

Cada módulo lista sus historias de usuario principales; las de fase 2 van marcadas.

### Usuarios y roles

1. Como administrador, quiero crear usuarios con nombre, apellido, teléfono, nombre de usuario, contraseña y rol, todos obligatorios. Los usuarios internos no tienen correo: inician sesión con su nombre de usuario y su contraseña. El nombre de usuario tiene de 3 a 30 caracteres (letras sin tildes, números, punto o guion bajo, sin espacios), no se puede repetir (sin distinguir mayúsculas) y solo lo cambia quien gestiona al usuario. El teléfono lleva exactamente 8 dígitos, solo números (sin letras, espacios ni símbolos), no se puede repetir entre usuarios y se puede editar después. La contraseña lleva mínimo 8 caracteres. La regla de 8 dígitos aplica a todo teléfono del sistema (usuarios, clientes, proveedores y pedidos), pero solo el de usuarios es único: el de un cliente se puede repetir, para controlar el acceso.
2. Como administrador, quiero desactivar un usuario sin borrarlo, para conservar su historial.
3. Como usuario, quiero iniciar sesión y cambiar mi propia contraseña, escribiendo primero la actual. Como administrador, quiero restablecer la contraseña de un usuario que no sea administrador; el administrador le asigna la nueva contraseña y el usuario puede quedarse con ella o cambiarla después. Un administrador no puede cambiar la contraseña de otro administrador; eso solo lo hace el superadministrador.
4. Como superadministrador (dueño), quiero crear, editar, desactivar y restablecer la contraseña de los administradores, para tener siempre el control final del sistema; nadie puede desactivarme ni quitarme el rol.

### Productos

1. Como administrador, quiero registrar un modelo con marca, categoría (por ejemplo deportivo, formal, sandalia), género, descripción y precio base. Cada producto debe tener al menos una imagen para poder guardarse. No se manejan colores: el mismo modelo en otro color se registra como otro producto, con sus propias fotos. Las imágenes se reducen y optimizan al subirlas, y se guardan en Amazon S3, no en la base de datos.
2. Como administrador, quiero registrar las variantes de cada modelo por talla, con la talla tal como viene marcada en la caja (un número entero, sin medias tallas; lo exacto se anota en las medidas), con su propio precio (algunas tallas del mismo estilo cuestan más; el precio base del modelo se propone por defecto y puedo asignar un precio a un rango de tallas de una vez), con medidas opcionales en centímetros (largo de plantilla, alto, ancho) y una descripción de medidas, porque la misma talla varía entre marcas; cada una con su código (SKU) y su código de barras: se escanea el del fabricante cuando lo trae, se ingresa a mano, o el sistema genera uno interno e imprime la etiqueta. Las tallas de un mismo producto pueden compartir el código de barras de su caja, aunque tengan precios distintos; dos productos nunca comparten código. Al escanear un código compartido se muestran esas tallas y se elige la que se vende o se compra, así el movimiento queda en la talla correcta (decidido en la Entrega 2).
3. Como vendedor, quiero buscar un producto por nombre, código o código de barras.
4. Como administrador, quiero decidir qué productos se publican en el catálogo en línea. Solo el administrador puede publicar, y se publica el producto completo con todas sus tallas. Todo producto nuevo se crea como no publicado; aparece en la tienda en línea solo cuando lo publico, y puedo despublicarlo cuando quiera. Un producto no publicado se puede vender igual en la tienda física.

### Inventario

1. Como bodeguero, quiero ver las existencias de cada variante.
2. Como bodeguero, quiero registrar ajustes (conteo físico, producto dañado) con un motivo obligatorio, solo si el administrador me asignó ese permiso; por defecto el rol Bodeguero no lo tiene.
3. Como administrador, quiero ver el historial de movimientos de cada variante: compras, ventas, ajustes y devoluciones.
4. Como administrador, quiero una alerta cuando una variante baje de su existencia mínima. La alerta está en el Inicio (con `inventario.ver`): cuenta las tallas agotadas y las que están bajo mínimo, y muestra las 5 más urgentes (primero las agotadas, luego las de menos pares). Solo avisan las tallas activas de productos activos, y una existencia mínima de 0 significa "no me avises".

### Proveedores y compras

1. Como administrador, quiero registrar proveedores con nombre obligatorio; NIT, teléfono, correo y dirección son opcionales. El nombre no se repite (sin distinguir mayúsculas); el NIT se valida con su dígito verificador de la SAT y sí se puede repetir, por ejemplo para dos sucursales del mismo proveedor (decidido en la Entrega 2). Los proveedores no se borran: se desactivan.
2. Como bodeguero, quiero registrar una compra con su detalle (variante, cantidad, costo unitario), que sume al inventario al confirmarla. La compra se arma en borrador: proveedor (obligatorio y activo), fecha (no posterior a hoy) y número de documento del proveedor (opcional); recibe su número C-000001 al crearse. Lleva una línea por talla, solo de tallas activas de productos activos; en borrador las líneas se agregan, se corrigen o se quitan (todavía no movieron inventario). Si el costo pasa del precio de venta, el sistema avisa pero no lo impide. Confirmada, ya no cambia (decidido en la Entrega 2).
3. Como administrador, quiero anular una compra mal registrada, revirtiendo su efecto en el inventario. Anular una compra confirmada exige el permiso `compras.anular`; un borrador lo anula quien registra compras, sin tocar el inventario. No se pide motivo. Una compra anulada no se borra; la lista no la muestra salvo con el filtro Anuladas. Si algún par de esa compra ya se vendió y no alcanza la existencia, el sistema no permite anularla y dice qué tallas faltan; la diferencia se corrige con un ajuste (decidido en la Entrega 2).

### Ventas en tienda

1. Como vendedor, quiero registrar una venta en efectivo con su detalle, que descuente del inventario.
2. Como vendedor, quiero capturar NIT o “CF” y nombre del comprador en cada venta.
3. Como vendedor, quiero imprimir o mostrar un comprobante de venta.
4. Como administrador, quiero anular una venta o registrar una devolución, que regrese el producto al inventario.

### Reportes

1. Como administrador, quiero ver ventas por día, semana y mes, y por vendedor.
2. Como administrador, quiero ver los productos más vendidos y los que no se mueven.
3. Como administrador, quiero ver el valor del inventario a costo y a precio de venta.

### Tienda en línea (fase 2)

1. Como cliente, quiero ver el catálogo con fotos, filtrar por talla, marca y precio, y ver solo los productos publicados; las tallas sin existencia aparecen deshabilitadas y un producto sin existencia en ninguna talla se muestra como “Agotado” sin poder agregarse al carrito.
2. Como cliente, quiero registrarme con correo y contraseña o continuar con Google, agregar productos al carrito y hacer un pedido con mi dirección de envío.
3. Como cliente, quiero ver el estado de mi pedido.
4. Como vendedor, quiero ver los pedidos nuevos y actualizar su estado (preparado, enviado, entregado) hasta la entrega; no necesitan que yo los confirme.

### Ofertas (fase 2)

1. Como administrador, quiero crear una oferta con fecha de inicio y fin, aplicada a productos, categorías o marcas, como porcentaje o monto fijo.
2. Como cliente, quiero ver el precio original tachado y el precio en oferta.

## Reglas de negocio

### Productos e inventario

- El inventario se lleva por variante (modelo + talla), nunca por modelo: es lo que el cliente compra y lo que se agota.
- La existencia no se edita a mano. Se calcula a partir de movimientos (compra, venta, ajuste, devolución, anulación), y cada movimiento guarda usuario, fecha y motivo.
- No se puede vender una variante sin existencia.
- El costo de cada compra queda guardado para calcular la ganancia por venta.

* No hay un registro previo del inventario. El calzado que ya está en la tienda se registra como la primera compra; no hay importación con plantilla ni conteo inicial (decidido en la Entrega 2).
* El costo de compra se registra con IVA incluido, tal como se pagó al proveedor (decidido en la Entrega 2).
* Un ajuste es de una talla a la vez, con motivo obligatorio en texto libre. Tiene dos formas: sacar o agregar pares, o escribir cuántos se contaron (el sistema calcula la diferencia; si coincide, no hay nada que ajustar). Lo que entra por ajuste va al costo promedio y no lo cambia; una talla que nunca entró por compra no recibe pares por ajuste: se registran como compra (decidido en la Entrega 2).

### Precios e impuestos

- Los precios se muestran con IVA incluido (12%), como es costumbre en Guatemala, y el sistema guarda el desglose de IVA por línea de venta.
- Cada venta guarda el precio que se cobró en ese momento, para que un cambio de precio posterior no altere ventas pasadas.

* Ninguna variante se puede vender por debajo de su costo de compra, ni en tienda ni en línea. El costo de referencia es el costo promedio ponderado de sus compras.
* La regla también aplica a las ofertas: el sistema rechaza una oferta si el precio final de alguna variante queda por debajo de su costo.

### Ofertas

- Una oferta tiene fecha de inicio y fin, y se activa y desactiva sola.
- El precio base del producto nunca se modifica; la oferta calcula el precio final.
- Si a un producto le aplican dos ofertas, se usa la de mayor descuento; no se acumulan.
- La oferta aplica igual en tienda y en línea, salvo que se marque como solo en línea.

### Pagos

- En tienda: solo efectivo.
- En línea: solo pago contra entrega.
- El pago se registra como un registro aparte de la venta (método, monto, fecha), para que agregar tarjeta después sea solo un método nuevo.

### Pedidos en línea y envíos

Hay tres formas de atender a un cliente, y no son tipos de cliente sino tipos de venta:

| Forma | Datos obligatorios | Pago | Existencia |
| --- | --- | --- | --- |
| Compra en tienda | Ninguno: se registra como CF; nombre y NIT solo si el cliente los da | Efectivo al momento | Se descuenta al vender |
| Pedido con envío | Nombre, teléfono, departamento, municipio y dirección | Contra entrega | Se descuenta cuando el cliente confirma el pedido |
| Reserva para recoger en tienda | Nombre y teléfono | Efectivo al recoger | Se reserva por 24 horas; si no llega, la reserva vence sola y el producto vuelve a estar disponible |

Al recoger, el vendedor busca la reserva por número o teléfono y la convierte en venta; el cliente puede llevarse todo, parte o nada.

Reservas: no se pide anticipo. Las crea el cliente desde la tienda en línea, o el personal desde el panel con el permiso `reservas.crear` (por defecto lo tienen Administrador y Vendedor). Para evitar abusos al no haber anticipo, un mismo teléfono puede tener como máximo 2 reservas activas.

- Cuando el cliente llena todos sus datos y presiona “Confirmar pedido”, el pedido queda registrado como venta: la existencia se descuenta en ese momento, sin confirmación del personal. El pago queda pendiente hasta que la empresa de envíos lo cobre. Si el cliente no recibe el paquete o no lo encuentran, el pedido pasa a Devuelto y los pares regresan al inventario cuando llegan de vuelta a la tienda.
- Estados del pedido: Vendido → Preparado → Enviado → Entregado y pagado. Desde Vendido, Preparado o Enviado puede pasar a Cancelado o Devuelto, y el producto regresa al inventario.
- El pedido guarda departamento, municipio, dirección, teléfono, empresa de envío y número de guía.
- Las empresas de envío son Forza y Cargo Expreso. El costo de envío no es fijo: varía por destino y empresa, y se suma al total del pedido.

Forza no cobra por departamento sino por zona, según la distancia entre el municipio de la tienda y el del cliente. Sus precios publicados para el servicio con cobro contra entrega (COD) son tarifas “desde”, vistas el 21 de diciembre de 2026 ([fuente](https://www.forzadelivery.com/gt/nuestros-servicios/servicio-cod/)):

| Zona Forza | Destino | Desde (Q) |
| --- | --- | --- |
| Metro | Municipios metropolitanos del departamento de Guatemala | 24 |
| Local | Mismo municipio | 28 |
| Capital | Ciudad capital | 34 |
| Departamental | Mismo departamento | 34 |
| Regional | Misma región | 36 |
| Nacional | Otra región | 38 |
| Foránea Petén | Cualquier destino en Petén | 40 |
| Especial | Destinos remotos de una lista de Forza | 48 |

A cada envío se suman Q1 por libra adicional, Q4 de servicio COD y 1.5% de seguro sobre el valor declarado. Por el dinero cobrado, Forza retiene 4% (mínimo Q4), lo transfiere a la cuenta bancaria de la tienda el mismo día de la entrega y cobra hasta Q5,000 por paquete.

La tienda está en Purulhá, Baja Verapaz (región Norte). Aplicando las zonas de Forza desde ese origen, la estimación es: Purulhá Q28 (Local), resto de Baja Verapaz Q34 (Departamental), Alta Verapaz Q36 (Regional), Petén Q40, y el resto del país, incluida la capital, entre Q34 y Q38. Esta asignación es una estimación y hay que confirmarla con Forza.

Reglas para el sistema:

- El admin mantiene una tabla de tarifas por empresa y zona, y una tabla que asigna cada municipio a su zona. Al hacer el pedido, el sistema calcula el envío a partir del municipio y el peso.
- El cliente paga el envío calculado. Las comisiones de COD y el seguro se registran como gasto de la tienda en cada pedido, para conocer la ganancia real.
- Un pedido contra entrega no puede pasar de Q5,000.
- Al conciliar, el sistema compara lo cobrado por cada pedido con lo depositado por la empresa de envíos.

### Devoluciones

- El cliente tiene 24 horas desde la entrega (o desde la compra en tienda) para reclamar una devolución; después de ese plazo el sistema no permite registrarla. Toda devolución exige un motivo elegido de una lista (talla incorrecta, defecto, producto equivocado, no le gustó, otro), con detalle escrito cuando es “otro”. Una devolución queda ligada a la venta original y regresa el producto al inventario si está en buen estado, o lo registra como merma si no.

### Cuentas de clientes

- El cliente puede comprar como invitado, sin cuenta, dando nombre, teléfono y dirección. Si quiere cuenta, la crea con correo y contraseña o entra con Google. Si el correo ya existe, ambas formas se vinculan a la misma cuenta.
- Con Google solo se piden los permisos básicos (nombre, correo y foto), que no requieren revisión de seguridad de Google.
- Antes de publicar se necesitan una política de privacidad y términos de servicio en el dominio propio, el dominio verificado en Google Search Console y la pantalla de consentimiento configurada en Google Cloud.
- Los usuarios internos (superadministrador, administrador, vendedor, bodeguero) entran solo con su nombre de usuario y contraseña; no tienen correo ni entran con Google.

### Comprobante por WhatsApp

- Al confirmar una venta o un pedido, el sistema genera el comprobante como imagen y lo envía al WhatsApp del cliente mediante la API de WhatsApp Business (Cloud API) de Meta.
- El envío usa una plantilla de categoría “utilidad” aprobada por Meta, con la imagen como encabezado.
- Solo se envía si el cliente dio su número y aceptó recibir el comprobante por WhatsApp; esa aceptación queda guardada con fecha.
- El envío va detrás de una interfaz (por ejemplo `INotificacionService`) y en segundo plano: si WhatsApp falla, la venta se registra igual y el envío se reintenta.
- Cada envío guarda su estado (enviado, entregado, fallido) para poder reenviarlo desde el panel.

### Preparación para factura electrónica

- Cada venta guarda NIT (o CF), nombre y dirección del comprador, y el desglose de IVA.
- La venta tiene campos reservados para el número de autorización, serie y número del documento FEL, vacíos por ahora.
- La emisión de documentos se programa detrás de una interfaz (por ejemplo `IFacturacionService`) con una implementación que no hace nada; después se agrega la del certificador elegido.

## Requisitos no funcionales y decisiones técnicas

| Tema | Decisión |
| --- | --- |
| Backend | API REST en ASP.NET Core (.NET), con Entity Framework Core |
| Base de datos | PostgreSQL |
| Frontend | React con TypeScript, Tailwind CSS y componentes shadcn/ui: un panel administrativo y, en fase 2, la tienda pública. Ambos son PWA: se pueden instalar en el celular o la computadora como una app, sin pasar por una tienda de aplicaciones |
| Hosting | VPS en AWS, con copia de seguridad diaria automática de la base de datos |
| Seguridad | HTTPS obligatorio, contraseñas con hash, autenticación con JWT, permisos validados en el backend |
| Auditoría | Cada registro guarda quién lo creó o modificó y cuándo (creado\_por, creado\_en, actualizado\_por, actualizado\_en), también los roles al cambiar sus permisos; no se guarda un historial aparte de cambios. Nada se borra físicamente, se anula o desactiva |
| Uso en tienda | El panel debe funcionar bien en computadora y tableta; la tienda pública, primero en celular |
| Extensibilidad | Facturación y pagos detrás de interfaces, para integrar FEL y tarjeta sin tocar el resto |
| Rendimiento | Unas 3 personas usarán el panel; un VPS pequeño basta. Búsqueda de producto en menos de 1 segundo con varios miles de variantes |

Uso sin internet: la PWA abre sin conexión si el usuario ya tenía una sesión activa, y muestra en modo solo lectura los datos que consultó por última vez, con un aviso visible de que está sin conexión. Ventas, compras, ajustes, pedidos y cualquier otro movimiento quedan bloqueados hasta que vuelva la conexión, para evitar conflictos de sincronización. Iniciar sesión por primera vez siempre requiere internet.

Los detalles de arquitectura (capas del backend, estructura del frontend, diagrama de datos) se definen en el paso 2 del plan.

## Preguntas abiertas para el cliente

- [ ] Confirmar con Forza (tel. 1753) las tarifas reales con una cuenta empresarial; las publicadas son mínimas y pueden mejorar por volumen.
- [ ] Pedir a Cargo Expreso su tabla de tarifas, comisión por cobro contra entrega y tiempo de depósito; no las publica en su sitio.
- [ ] Confirmar con Forza qué zona aplica a cada destino saliendo desde Purulhá, Baja Verapaz, y si Purulhá cae en su lista de destinos especiales.
- [x] ¿En qué formato está la lista de inventario actual? No hay ninguna: lo que ya está en la tienda entra como la primera compra (decidido).
