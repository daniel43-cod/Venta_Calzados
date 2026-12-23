# Sistema web de la zapatería

Sistema de inventario, compras, ventas y tienda en línea para una zapatería en Purulhá, Baja Verapaz.

- **Backend:** ASP.NET Core (.NET 10 LTS), Entity Framework Core, PostgreSQL
- **Frontend:** React + TypeScript + Vite, Tailwind CSS, PWA (panel en `/admin`, tienda en `/`)
- **Infraestructura:** Docker Compose en un VPS de AWS, imágenes y respaldos en Amazon S3

## Documentación

Ver [docs/README.md](docs/README.md): requisitos, modelo de datos, pantallas, backlog y bocetos.

## Requisitos para desarrollar

| Herramienta | Versión |
| --- | --- |
| .NET SDK | 10.0 |
| Node.js | 22 o superior |
| Docker Desktop | reciente |
| Git | reciente |

## Levantar el entorno local

```bash
# 1. Base de datos PostgreSQL en Docker (puerto 5433)
docker compose -f docker-compose.dev.yml up -d

# 2. Backend (http://localhost:5080, documentación de la API en /scalar)
cd backend
dotnet restore
dotnet run --project src/Zapateria.Api

# 3. Frontend (http://localhost:5173)
cd frontend
npm install
npm run dev
```

El frontend redirige `/api` al backend, así que en desarrollo no hace falta configurar CORS.

## Estructura

```
backend/
  Zapateria.slnx
  src/Zapateria.Domain          Entidades y reglas de negocio puras
  src/Zapateria.Application     Casos de uso, validaciones, interfaces
  src/Zapateria.Infrastructure  EF Core, PostgreSQL, S3, WhatsApp, Google
  src/Zapateria.Api             Controladores, autenticación, permisos
  tests/Zapateria.Tests         Pruebas unitarias y de integración
frontend/
  src/features/admin            Panel administrativo (/admin)
  src/features/tienda           Tienda pública (/)
  src/lib                       Cliente HTTP y utilidades
docs/                           Documentación del proyecto
infra/                          Archivos de despliegue (producción)
```

## Ramas

- `main`: producción. Solo se fusiona por pull request con CI en verde.
- `develop`: integración del trabajo diario.
- `feature/<nombre>`: una rama por tarea del backlog.
