# SICOD

Sistema de Control de Documentos de Devengo para un MVP académico orientado al área financiera y a mantenimientos.

## Objetivo

Permitir la generación, consulta e inactivación controlada de números de documentos, con consecutivo institucional anual, permisos por perfil y área, y trazabilidad de operaciones.

## Estado actual

El MVP se encuentra implementado y publicado. La aplicación utiliza autenticación real con Supabase Auth, consulta PostgreSQL mediante Supabase REST/RPC y aplica autorización mediante RLS, perfiles institucionales y áreas.

Funcionalidades disponibles:

- Inicio y cierre de sesión, recuperación de sesión y recuperación de contraseña.
- Perfiles `ADMIN` y `GENERATOR` con navegación protegida.
- Administración de usuarios Generadores mediante la Edge Function `admin-users`.
- Administración y consulta del catálogo de áreas mediante `admin-areas`.
- Generación de documentos DEV mediante `generate_document(text)`.
- Consulta de documentos y reportes.
- Inactivación con motivo obligatorio mediante `inactivate_document(uuid, text)`.
- Registro de auditoría para operaciones administrativas y documentales.
- Diagrama ERD general y detallado documentado en `DATABASE.md`.

La base de datos remota contiene las nueve tablas propias, RLS habilitado, los perfiles `GENERATOR` y `ADMIN`, y los estados `ACTIVE` e `INACTIVE`. Las credenciales administrativas de Supabase nunca se incluyen en Blazor ni en el repositorio.

## Estructura

```text
src/
  SICOD.Web/       # Blazor WebAssembly Standalone
  SICOD.Shared/    # Modelos, DTOs y constantes compartidos
supabase/
  migrations/      # Esquema, RLS y funciones transaccionales
  functions/
    admin-users/    # Administración segura de usuarios Generadores
    admin-areas/    # Administración segura de áreas
tests/
  SICOD.Tests/
docs/
.github/workflows/
```

## Requisitos locales

- .NET SDK 10.0.400 o compatible con .NET 10.
- Visual Studio Code con la extensión C# Dev Kit recomendada.
- Una Publishable Key de Supabase configurada localmente en `src/SICOD.Web/wwwroot/appsettings.Development.json`.

## Restaurar, compilar y ejecutar

Desde la raíz del repositorio:

```powershell
dotnet restore SICOD.sln
dotnet build SICOD.sln
dotnet run --project src/SICOD.Web/SICOD.Web.csproj
```

La aplicación local utiliza normalmente `http://localhost:5070`. La publicación utiliza la base `/SICOD/` y se sirve en GitHub Pages.

La URL pública es:

<https://sanijiro.github.io/SICOD/>

La Publishable Key es un valor público de cliente, pero no deben agregarse `service_role`, contraseñas ni secretos al repositorio. El secreto `SERVICE_ROLE_KEY` solo se utiliza en el entorno servidor de las Edge Functions.

## Tecnologías previstas

C#, .NET 10, Blazor WebAssembly Standalone, PostgreSQL, Supabase Auth, Supabase REST API, HTML5, CSS3, Bootstrap 5, GitHub, GitHub Actions y GitHub Pages. Codex se utilizará como asistente de IA durante las fases de desarrollo, revisión y documentación.

## Documentación

- [REQUISITOS_ASIGNACION.md](REQUISITOS_ASIGNACION.md): requisitos originales de la asignación.
- [REQUIREMENTS.md](REQUIREMENTS.md): requisitos funcionales y no funcionales.
- [ARCHITECTURE.md](ARCHITECTURE.md): arquitectura y componentes.
- [DATABASE.md](DATABASE.md): modelo relacional y diagramas ERD de las nueve tablas propias.
- [BUSINESS_RULES.md](BUSINESS_RULES.md): permisos, consecutivos e inactivación.
- [SECURITY.md](SECURITY.md): autenticación, autorización y riesgos.
- [DEPLOYMENT.md](DEPLOYMENT.md): publicación, CI/CD y demostración.

## Validación

- Compilación de la solución: correcta en la última validación.
- Pruebas automatizadas existentes: correctas en la última validación.
- GitHub Actions publica automáticamente la aplicación al hacer push a `main`.
- Supabase remoto fue verificado en modo de solo lectura para el esquema, RLS y funciones principales.

## Alcance pendiente

El proyecto es un MVP académico. Pueden quedar mejoras de endurecimiento, paginación, pruebas automatizadas adicionales y ampliaciones de reportes para una versión posterior; no forman parte de la entrega funcional actual.

