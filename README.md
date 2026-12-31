# Sistema web de la zapatería

Sistema de inventario, compras, ventas y tienda en línea para Calzados Ceniza, una zapatería en Purulhá, Baja Verapaz.

- **Backend:** ASP.NET Core (.NET 10 LTS), Entity Framework Core, PostgreSQL 17
- **Frontend:** React 19 + TypeScript + Vite, Tailwind CSS, PWA (panel en `/admin`, tienda en `/`)
- **Infraestructura:** Docker Compose en un VPS de AWS, imágenes y respaldos en Amazon S3

## Documentación

Ver [docs/README.md](docs/README.md): requisitos, modelo de datos, pantallas, backlog y bocetos.
Las reglas de trabajo y los estándares de ingeniería están en [CLAUDE.md](CLAUDE.md).

## Requisitos para desarrollar

| Herramienta | Versión |
| --- | --- |
| .NET SDK | 10.0 |
| Node.js | 24 LTS (o 22.12 o superior) |
| Docker Desktop | reciente |
| Git | reciente |

## Primera vez: preparar el entorno

### 1. Base de datos y almacén de fotos

Docker levanta dos servicios, ambos solo accesibles desde tu PC. Sus datos se guardan en volúmenes de Docker
y no se pierden al apagar los contenedores.

| Servicio | Puerto | Para qué |
| --- | --- | --- |
| PostgreSQL 17 | 5433 | Base de datos (el 5432 suele estar ocupado por un PostgreSQL instalado en Windows) |
| RustFS | 9000 (S3) y 9001 (consola web) | Fotos de productos. Es compatible con S3, así que el código es el mismo que con Amazon S3 en producción |

RustFS reemplaza a MinIO, que dejó de publicar imágenes de Docker. El bucket `zapateria-dev` se crea solo la primera
vez que arranca la API.

Las claves de los contenedores van en un archivo `.env` en la raíz del repositorio, que **no se sube a git**. Créalo
copiando la plantilla y cambia los dos valores por claves tuyas (solo sirven en tu PC; nunca las uses en producción):

```bash
cp .env.example .env      # en PowerShell: Copy-Item .env.example .env
docker compose -f docker-compose.dev.yml up -d
```

Si falta el `.env`, Docker Compose se detiene y dice qué clave falta. PostgreSQL solo toma `POSTGRES_PASSWORD` al crear
su volumen la primera vez: si después la cambias en `.env`, cámbiala también dentro de la base (`ALTER USER zapateria
PASSWORD '...'`). Para ver las fotos subidas, abre la consola en http://localhost:9001 (usuario `zapateria` y la
`RUSTFS_SECRET_KEY` de tu `.env`).

### 2. Secretos de desarrollo (user-secrets)

Los secretos **nunca** van en el repositorio. En desarrollo se guardan con user-secrets, fuera de la carpeta del proyecto.
Desde la carpeta `backend`, carga estas claves (los valores entre comillas son tuyos):

```bash
# Superadministrador: el dueño de la tienda. Se crea la primera vez que arranca la API.
dotnet user-secrets set "Superadmin:Nombre" "Nombre" --project src/Zapateria.Api
dotnet user-secrets set "Superadmin:Apellido" "Apellido" --project src/Zapateria.Api
dotnet user-secrets set "Superadmin:Telefono" "55551234" --project src/Zapateria.Api        # 8 dígitos, solo números
dotnet user-secrets set "Superadmin:Usuario" "nombre.usuario" --project src/Zapateria.Api   # 3 a 30: letras sin tildes, números, punto o guion bajo
dotnet user-secrets set "Superadmin:Contrasena" "una-contrasena-segura" --project src/Zapateria.Api  # mínimo 8 caracteres
```

Conexión a la base y clave del almacén de fotos, con las mismas claves de tu `.env`:

```bash
dotnet user-secrets set "ConnectionStrings:Zapateria" "Host=localhost;Port=5433;Database=zapateria;Username=zapateria;Password=TU_POSTGRES_PASSWORD" --project src/Zapateria.Api
dotnet user-secrets set "Almacenamiento:ClaveSecreta" "TU_RUSTFS_SECRET_KEY" --project src/Zapateria.Api
```

Clave para firmar los tokens de sesión (JWT), de al menos 32 caracteres. Genérala al azar; no hace falta verla ni anotarla:

```powershell
# PowerShell
dotnet user-secrets set "Jwt:ClaveFirma" ([Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(48))) --project src/Zapateria.Api
```

```bash
# Git Bash, Linux o macOS
dotnet user-secrets set "Jwt:ClaveFirma" "$(openssl rand -base64 48)" --project src/Zapateria.Api
```

Para revisar qué claves hay cargadas: `dotnet user-secrets list --project src/Zapateria.Api`.
Escribe el comando con `"Clave" "valor"` separados: si el valor queda dentro del nombre de la clave, la API no lo encuentra.

> El superadministrador solo se crea una vez. Cambiar después `Superadmin:*` no modifica la cuenta existente;
> para recuperarla si olvidas la contraseña, ver [Recuperar el superadministrador](#recuperar-el-superadministrador).

### 3. Migraciones

La API no arranca si la base tiene migraciones pendientes. Para aplicarlas (desde `backend`):

```bash
dotnet tool restore
dotnet ef database update --project src/Zapateria.Infrastructure --startup-project src/Zapateria.Api
```

## Trabajo diario

```bash
# Backend: http://localhost:5080 (documentación interactiva de la API en /scalar)
cd backend
dotnet run --project src/Zapateria.Api

# Frontend: http://localhost:5173 (tienda en /, panel en /admin)
cd frontend
npm install
npm run dev
```

El frontend redirige `/api` al backend, así que en desarrollo no hace falta configurar CORS.
Recuerda tener Docker Desktop encendido: sin la base de datos y el almacén de fotos la API no arranca.

## Pruebas y revisiones

```bash
# Backend: pruebas unitarias y de integración (las de integración levantan PostgreSQL y RustFS con Testcontainers: necesitan Docker)
cd backend
dotnet build Zapateria.slnx
dotnet test --solution Zapateria.slnx

# Frontend: pruebas de la lógica (reglas, esquemas, cliente HTTP) y compilación con revisión de tipos
cd frontend
npm test
npm run build
```

Antes de cada entrega, revisar dependencias vulnerables:

```bash
cd backend && dotnet list Zapateria.slnx package --vulnerable --include-transitive
cd frontend && npm audit
```

El `package.json` del frontend fuerza `glob` 15 (en `overrides`) porque `vite-plugin-pwa` trae una versión con avisos
de seguridad. Se puede quitar cuando `workbox-build` actualice esa dependencia y `npm audit` siga en cero.

El CI (`.github/workflows/ci.yml`) corre el build y las pruebas de backend y frontend en cada push y pull request.

## Recuperar el superadministrador

Nadie puede restablecer la contraseña del superadministrador desde el panel. Si la olvida, el desarrollador corre este
comando **en la máquina donde vive la API** (desde `backend`):

```bash
dotnet run --project src/Zapateria.Api -- restablecer-superadmin
```

Pide la contraseña nueva dos veces sin mostrarla en pantalla. Al terminar quita el bloqueo por intentos fallidos y
cierra todas las sesiones abiertas de esa cuenta. En el registro queda solo el id del usuario, nunca la contraseña.

## Estructura

```
backend/
  Zapateria.slnx
  src/Zapateria.Domain          Entidades y reglas de negocio puras
  src/Zapateria.Application     Casos de uso, validaciones, interfaces
  src/Zapateria.Infrastructure  EF Core, PostgreSQL, migraciones, seguridad (hash, JWT), fotos (S3, SkiaSharp)
  src/Zapateria.Api             Controladores, autenticación, permisos, comandos de servidor
  tests/Zapateria.Tests         Pruebas unitarias y de integración
frontend/
  src/components/ui             Componentes reutilizables (botones, campos, diálogos, tablas)
  src/features/sesion           Inicio de sesión, rutas protegidas, permisos
  src/features/admin            Estructura del panel (/admin): menú, inicio
  src/features/usuarios         Sección Usuarios: usuarios, roles y permisos
  src/features/mi-cuenta        Mi cuenta
  src/features/tienda           Tienda pública (/)
  src/lib                       Cliente HTTP, reglas compartidas y utilidades
docs/                           Documentación del proyecto
infra/                          Archivos de despliegue (producción)
```

## Ramas

- `main`: producción. Solo se fusiona por pull request con CI en verde.
- `develop`: integración del trabajo diario.
- `feature/<nombre>`: una rama por tarea del backlog.
