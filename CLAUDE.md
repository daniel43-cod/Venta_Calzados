# CLAUDE.md

Instrucciones para Claude (Claude Code en VS Code, terminal o la web) al trabajar en este repositorio.

## Cómo trabajar con Daniel

- Responde siempre en **español**, en frases completas y claras.
- Si algo no está claro o falta una decisión de negocio, **pregunta antes de suponer**. Nunca inventes reglas del negocio.
- Actúa como desarrollador e ingeniero de software senior: código de calidad de producción, explica el porqué de las decisiones y recomienda una opción. Si algo que pide Daniel va contra estos estándares, dilo y propone la alternativa.
- Daniel trabaja solo, unas 30 h por semana, sin fecha límite. Prefiere avanzar ordenado y documentado.
- No hagas commit ni push a menos que Daniel lo pida. Trabaja en ramas `feature/<nombre>` desde `develop`.

## Qué es el proyecto

Sistema web de inventario, compras, ventas y tienda en línea para **Calzados Ceniza**, una sola zapatería en Purulhá, Baja Verapaz, Guatemala.

- **Fase 1 (control interno):** usuarios, roles y permisos; catálogo (productos, variantes, marcas, categorías, colores, tallas); inventario; compras y proveedores; punto de venta; reportes.
- **Fase 2 (tienda en línea):** catálogo público, pedidos con envío, reservas para recoger, ofertas por temporada, comprobante por WhatsApp.

Documentación completa en `docs/` (léela si la tarea toca reglas de negocio, datos o pantallas):

- `docs/01-requisitos.md`: alcance, roles y permisos, historias de usuario, reglas de negocio.
- `docs/02-modelo-de-datos-y-arquitectura.md`: tablas, relaciones, inventario, seguridad, infraestructura.
- `docs/03-pantallas-flujos-y-backlog.md`: pantallas, flujos, estilo visual y entregas.
- `docs/bocetos/*.png` y `*.html`: bocetos aprobados. Antes de construir una pantalla, mira su PNG y toma colores, medidas y espaciados del HTML.
- **Nunca subas datos sensibles a git**, como claves de API, contraseñas, tokens o archivos `.env`.

Si encuentras una contradicción entre estos documentos y el código o lo que pide Daniel, pregúntale cuál manda.

## Estándares de ingeniería (obligatorios)

### Diseño y código
- **SOLID**, **DRY** (sin duplicar lógica de negocio), **KISS** y **YAGNI** (no construir lo que el backlog no pide).
- Arquitectura limpia: la lógica de negocio vive en Domain/Application, nunca en controladores ni componentes React. Inyección de dependencias por interfaces.
- Métodos cortos y con un solo propósito, nombres que expliquen la intención. Nada de "números mágicos": constantes o configuración.
- C#: nullable activado y sin advertencias nuevas, `async`/`await` con `CancellationToken` de punta a punta, records para DTOs, nada de `catch` vacíos.
- TypeScript en modo estricto, sin `any`. Validación de formularios con Zod compartiendo el esquema entre formulario y llamada a la API.
- Errores de la API en formato **ProblemDetails (RFC 9457)**. API REST con verbos y códigos HTTP correctos, paginación en todo listado.

### Base de datos (PostgreSQL)
- Todo cambio de esquema por **migración de EF Core**, revisada antes de aplicarse. Nunca editar una migración ya aplicada.
- **Índices**: en cada clave foránea, en columnas de búsqueda frecuente (nombre de usuario, correo, SKU, código de barras, número de venta, teléfono) y en filtros de reportes (fechas, estado). Índices únicos donde la regla lo exige. Justifica cada índice; no indexar por indexar.
- Restricciones en la base, no solo en código: `NOT NULL`, `UNIQUE`, `CHECK` (por ejemplo existencia ≥ 0), claves foráneas.
- Evitar N+1: proyecciones con `Select`, `AsNoTracking` en lecturas, `Include` solo cuando hace falta.
- Transacciones explícitas en operaciones que mueven inventario o dinero; bloqueo de filas con `SELECT ... FOR UPDATE`.
- Dinero en `numeric(12,2)`, fechas en UTC (`timestamptz`) y mostradas en hora de Guatemala.

### Seguridad (OWASP Top 10 y ASVS nivel 2 como guía)
- Toda entrada se valida en el servidor (FluentValidation), aunque el front ya valide.
- Solo consultas parametrizadas (EF Core / LINQ). Prohibido concatenar SQL.
- Contraseñas con hash seguro (PasswordHasher de ASP.NET Core); nunca se guardan, registran ni devuelven en texto.
- JWT de corta duración + refresh token rotativo guardado con hash y revocable. Autorización por permiso: cada endpoint exige un permiso, salvo login y refresh (públicos, con límite de peticiones) y Mi cuenta (perfil, cambiar mi contraseña y logout: solo sesión iniciada). Todo lo demás se deniega por defecto.
- **Rate limiting** en login y endpoints públicos; bloqueo temporal tras varios intentos fallidos.
- Encabezados de seguridad (HSTS, CSP, X-Content-Type-Options, Referrer-Policy), CORS restringido, HTTPS siempre en producción.
- Secretos solo en user-secrets (desarrollo) o variables de entorno (producción). Nunca en el repo ni en logs.
- Subida de imágenes: validar tipo y tamaño real, renombrar, guardar en S3 privado y servir con URL firmada o CDN.
- Proteger contra XSS (no usar `dangerouslySetInnerHTML`), IDOR (verificar que el recurso pertenece o es accesible al usuario) y asignación masiva (DTOs explícitos, nunca enlazar entidades directo).
- Auditoría: cada tabla guarda `creado_por`, `creado_en`, `actualizado_por`, `actualizado_en` (también los roles al cambiar sus permisos). **No** se crean tablas de historial de cambios aparte; el único historial es `movimientos_inventario`.
- Dependencias al día; revisar `dotnet list package --vulnerable` y `npm audit` antes de cada entrega.

### Pruebas y calidad
- Pruebas unitarias de toda regla de negocio (Domain/Application) y pruebas de integración de los endpoints críticos con PostgreSQL real (Testcontainers).
- Una corrección de error llega con una prueba que lo reproduce.
- Accesibilidad **WCAG 2.2 AA**: contraste, etiquetas en campos, navegación con teclado, objetivos táctiles de 44 px.
- Rendimiento: listados paginados, imágenes optimizadas, carga diferida de rutas en React.

### Git
- Commits pequeños con mensajes en español tipo **Conventional Commits** (`feat:`, `fix:`, `refactor:`, `test:`, `docs:`).
- Una rama por tarea; pull request a `develop` con CI en verde.

## Stack y comandos

- Backend: ASP.NET Core **.NET 10 LTS**, EF Core + Npgsql, PostgreSQL 17, FluentValidation, Serilog, Scalar.
- Frontend: **React 19 + TypeScript + Vite 8**, Tailwind 4 (+ shadcn/ui), React Router, TanStack Query, Zustand, Zod + React Hook Form, PWA.
- Producción: Docker Compose + Caddy en un VPS de AWS; imágenes y respaldos en S3.

```bash
docker compose -f docker-compose.dev.yml up -d            # PostgreSQL (5433) y RustFS para fotos (9000, consola 9001)
cd backend && dotnet build Zapateria.slnx                  # compilar
cd backend && dotnet test --solution Zapateria.slnx        # pruebas (Microsoft.Testing.Platform)
cd backend && dotnet run --project src/Zapateria.Api       # API en http://localhost:5080 (/scalar)
cd frontend && npm run dev                                 # http://localhost:5173 (/ tienda, /admin panel)
cd frontend && npm run build                               # typecheck + build
```

Antes de dar una tarea por terminada, corre build y pruebas de lo que tocaste. El CI (`.github/workflows/ci.yml`) corre lo mismo en cada push y pull request.

## Arquitectura del backend

Monolito modular con arquitectura limpia, 4 proyectos:

- `Zapateria.Domain`: entidades y reglas puras. No depende de nada.
- `Zapateria.Application`: casos de uso, validaciones (FluentValidation), interfaces (`IAlmacenamiento`, `IFacturacionService`, etc.).
- `Zapateria.Infrastructure`: EF Core/PostgreSQL, S3, WhatsApp, Google. Implementa las interfaces de Application.
- `Zapateria.Api`: endpoints, autenticación JWT, autorización por permiso.

Dependencias: Api → Application → Domain; Infrastructure → Application.

## Reglas que el código debe respetar

- **Nombres en español** (entidades, tablas, endpoints, componentes). Tablas y columnas en `snake_case` (convención ya configurada).
- **Permisos fijos en código** (`Zapateria.Domain/Seguridad/Permisos.cs`). No se crean desde el front. Los **roles** sí se crean desde el panel, tienen estado activo/inactivo y reciben permisos del catálogo. Cada endpoint exige un permiso, salvo login y refresh (públicos, con límite de peticiones) y Mi cuenta (perfil, cambiar mi contraseña y logout: solo sesión iniciada).
- **Jerarquía de roles:** hay **un solo Superadministrador** (el dueño de la tienda): rol de sistema fijo, con todos los permisos, que nadie puede desactivar, cambiar de rol ni restablecerle la contraseña desde el panel; se siembra desde la configuración (user-secrets en desarrollo). Solo él gestiona a los **Administradores**. El rol Administrador también es de sistema: por defecto tiene todos los permisos y solo el superadmin puede quitarle o devolverle permisos. Un permiso nuevo del catálogo se agrega solo al rol Administrador la primera vez que aparece; lo que el superadmin le quitó sigue quitado. Un admin gestiona al resto, pero no a otros admins ni al superadmin, y no puede dar permisos que no tiene. `usuarios.gestionar` y `roles.gestionar` solo pueden estar en el rol Administrador; ningún rol normal los recibe. La regla se valida en la API y en la base (índice único parcial). Recuperación del superadmin: comando de servidor `restablecer-superadmin`, solo para el desarrollador.
- Usuario interno: nombre, apellido, teléfono, **nombre de usuario**, contraseña y rol **obligatorios**. No tiene correo: inicia sesión con **nombre de usuario y contraseña**. Teléfono: **exactamente 8 dígitos**, solo números (sin letras, espacios ni símbolos), **único** entre usuarios; se valida en el front, en la API y en la base (`CHECK` + índice único). Nombre de usuario: de 3 a 30 caracteres (letras sin tildes, números, punto o guion bajo, sin espacios), único sin distinguir mayúsculas y guardado en minúsculas; solo lo cambia quien gestiona al usuario, nunca el propio usuario. El teléfono se puede editar. Contraseña de mínimo 8 caracteres. Nadie se desactiva ni se cambia el rol a sí mismo, y en la lista de usuarios no se muestran los que uno no puede gestionar.
- **Todo teléfono del sistema** (usuarios, clientes, proveedores, pedidos) lleva exactamente 8 dígitos numéricos. Solo el de usuarios es único; el de clientes se puede repetir (invitados que compran varias veces). El admin puede cambiar la contraseña de usuarios de nivel inferior y no se obliga a cambiarla.
- Producto → variantes (color + talla), con medidas opcionales (`largo_plantilla_cm`, `alto_cm`, `ancho_cm`, `descripcion_medidas`). Cada producto lleva al menos una imagen (S3). Se crea **no publicado**; solo se publica con al menos una variante activa y solo lo publica quien tiene `productos.gestionar`.
- **Tallas EU y US:** cada talla tiene su sistema (EU o US) y cada variante usa la talla tal como viene marcada en la caja; **no hay equivalencia automática** (cambia según la marca). EU es el sistema principal: se muestra "40" y en US "US 7.5". Se siembran EU 17–46 y US 5–13 con medias tallas.
- **Precio por variante:** cada variante tiene su propio precio (unas tallas cuestan más que otras); el `precio_base` del producto solo es el valor que se propone al crear variantes. SKU automático y editable: código del producto + abreviatura del color + talla (`RX-NEG-40`, `RX-NEG-US7.5`). Código de barras de fábrica, a mano o generado (EAN-13 interno con prefijo 2). Color con hexadecimal opcional; peso del producto opcional.
- Existencia por variante en la tabla **`existencias`**, que solo cambia mediante `movimientos_inventario` (inmutables). Cada operación que mueve inventario es **una transacción** con `SELECT ... FOR UPDATE`.
- Costo **promedio ponderado**. Nada se vende ni se pone en oferta por debajo del costo.
- Dinero en `numeric(12,2)` / `decimal`, nunca `float`/`double`.
- Nada se borra físicamente: se **anula** o se **desactiva**.
- Tres formas de venta: en tienda (CF, efectivo); pedido con envío (contra entrega; al confirmar ya es venta y descuenta existencia; si no se entrega → Devuelto y regresa al inventario); reserva para recoger (sin anticipo, vence en 24 h, máximo 2 activas por teléfono).
- Devoluciones solo dentro de 24 h, con motivo obligatorio.
- Numeración: ventas `V-000123`, pedidos `P-000045`.
- Sin factura FEL por ahora, pero dejar campos NIT/CF, desglose de IVA 12 % e `IFacturacionService` listos.
- Sin internet la PWA es **solo lectura**: bloquear toda escritura.

## Estilo visual (aprobado, no hacer un front genérico)

- Colores (tokens en `frontend/src/index.css`): tinta `#1A1714` (primario y menú lateral, con costura punteada dorada), café `#4A3426`, dorado `#B8862B` (acento; texto en `#8A6116`), fondo de página blanco `#FFFFFF`, campos de formulario `#FBF9F5`, bordes `#E5E0D8`, gris `#6B645C`.
- Tarjetas: esquinas de 16 px, sombra suave, borde `#EFEAE2`, ícono dorado en círculo crema junto al título. Productos siempre con miniatura; colores con círculo del color real; estados en pastillas (verde existencia/vuelto, ámbar bajo mínimo, rojo agotado). Botón principal dorado con relieve.
- Tipografía: **Fraunces** para títulos, **Inter** para el texto.
- El menú del panel muestra solo las secciones ya construidas, filtradas por los permisos del usuario; cada sección se agrega al menú en su entrega.
- Sigue los bocetos. Si una pantalla no tiene boceto, mantén el mismo lenguaje visual y consulta.

## Plan de entregas

0 Base (login, usuarios, roles, permisos) · 1 Catálogo · 2 Inventario y compras · 3 Punto de venta · 4 Puesta en producción · 5 Tienda · 6 Pedidos con envío · 7 Reservas · 8 Ofertas · 9 WhatsApp.
