# SICOD

Sistema de Control de Documentos de Devengo para un MVP académico orientado al área financiera y a mantenimientos.

## Objetivo

Permitir la generación, consulta e inactivación controlada de números de documentos, con consecutivo institucional anual, permisos por perfil y área, y trazabilidad de operaciones.

## Estado actual

La Fase 2 creó la solución y la estructura técnica inicial compilable. La aplicación solo muestra una página de verificación; todavía no contiene autenticación, conexión real con Supabase, módulos funcionales ni cambios en la base de datos.

## Estructura

```text
src/
  SICOD.Web/       # Blazor WebAssembly Standalone
  SICOD.Shared/    # Modelos, DTOs y constantes compartidos
supabase/
  migrations/      # Reservado; sin migraciones en esta fase
  functions/
    admin-users/   # Reservado para la Edge Function futura
tests/
  SICOD.Tests/
docs/
.github/workflows/
```

## Requisitos locales

- .NET SDK 10.0.400 o compatible con .NET 10.
- Visual Studio Code con la extensión C# Dev Kit recomendada.

## Restaurar, compilar y ejecutar

Desde la raíz del repositorio:

```powershell
dotnet restore SICOD.sln
dotnet build SICOD.sln
dotnet run --project src/SICOD.Web/SICOD.Web.csproj
```

La consola mostrará la URL local de la aplicación. Abrirla en el navegador para comprobar la página inicial de SICOD.

No se requieren credenciales de Supabase para esta fase; los archivos de configuración contienen únicamente valores vacíos.

## Tecnologías previstas

C#, .NET 10, Blazor WebAssembly Standalone, PostgreSQL, Supabase Auth, Supabase REST API, HTML5, CSS3, Bootstrap 5, GitHub, GitHub Actions y GitHub Pages. Codex se utilizará como asistente de IA durante las fases de desarrollo, revisión y documentación.

## Documentación

- [REQUISITOS_ASIGNACION.md](REQUISITOS_ASIGNACION.md): requisitos originales de la asignación.
- [REQUIREMENTS.md](REQUIREMENTS.md): requisitos funcionales y no funcionales.
- [ARCHITECTURE.md](ARCHITECTURE.md): arquitectura y componentes.
- [DATABASE.md](DATABASE.md): modelo relacional preliminar de nueve tablas propias.
- [BUSINESS_RULES.md](BUSINESS_RULES.md): permisos, consecutivos e inactivación.
- [SECURITY.md](SECURITY.md): autenticación, autorización y riesgos.
- [DEPLOYMENT.md](DEPLOYMENT.md): publicación, CI/CD y demostración.

## Próxima fase

La implementación solo debe comenzar después de confirmar las decisiones pendientes, revisar esta documentación y autorizar expresamente el avance.

