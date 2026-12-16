# Arquitectura técnica

## Propuesta

Arquitectura cliente-servidor estática: Blazor WebAssembly Standalone en .NET 10 se publica como archivos estáticos en GitHub Pages. El cliente usa Supabase Auth para identidad y Supabase REST API para datos. PostgreSQL, RLS y funciones de base de datos concentran las garantías de autorización e integridad.

```mermaid
flowchart LR
  U[Usuario] --> GH[GitHub Pages]
  GH --> B[Blazor WASM .NET 10]
  B --> A[Supabase Auth]
  B --> R[Supabase REST API]
  B --> E[Edge Function administrativa protegida]
  E --> A
  R --> P[(PostgreSQL + RLS)]
  P --> F[Funciones transaccionales]
  B --> CSS[HTML5 + Bootstrap 5 + CSS propio]
```

## Componentes

- **Presentación:** páginas Blazor, componentes reutilizables, navegación protegida y validación de usabilidad.
- **Estado de sesión:** cliente oficial/HTTP compatible con Supabase Auth; tokens almacenados y renovados según el mecanismo soportado por la librería elegida.
- **Servicios de aplicación:** servicios C# para autenticación, documentos, reportes y administración; no contienen secretos.
- **Administración segura de cuentas:** una Supabase Edge Function protegida recibe solicitudes autenticadas del Administrador, permite administrar únicamente cuentas Generador y usa la API administrativa de Supabase Auth en el servidor. Debe rechazar operaciones sobre cuentas Administrador. Su secreto nunca se entrega al cliente.
- **Acceso a datos:** Supabase REST API con JWT del usuario, consultas parametrizadas y funciones RPC para operaciones críticas.
- **Base de datos:** PostgreSQL con modelo relacional, RLS, constraints, triggers o funciones de auditoría cuando corresponda.
- **Entrega:** repositorio GitHub, GitHub Actions para restore/build/publish y GitHub Pages para el artefacto estático.

## Módulos y dependencias

1. Autenticación y sesión → todos los módulos protegidos.
2. Usuarios, perfiles y áreas → autorización, contexto de consulta y gestión administrativa de cuentas Generador.
3. Documentos y consecutivos → generación y consulta.
4. Inactivaciones → documentos y auditoría.
5. Reportes → documentos, áreas y estados.
6. Auditoría → operaciones de todos los módulos.

## Decisiones técnicas

GitHub Pages es compatible con Blazor WASM porque sirve archivos estáticos; deben configurarse `base href`, fallback de rutas (por ejemplo, `404.html`/redirección) y nombres de archivo sensibles a mayúsculas. Supabase es un servicio externo accesible desde el navegador, por lo que el cliente solo usará la clave pública `anon` y RLS. Las operaciones administrativas de Auth se delegarán a la Edge Function protegida; la función validará que el objetivo sea una cuenta Generador y ningún secreto administrativo viajará al navegador.

## Riesgos de arquitectura

El cliente es inspeccionable y no confiable; por eso todas las operaciones sensibles se autorizan en RLS/RPC. Las rutas SPA pueden devolver 404 al recargar; se mitigará con configuración de GitHub Pages. La latencia y límites de los planes gratuitos se tratarán con consultas paginadas y reportes acotados. La compatibilidad exacta del SDK Supabase con .NET 10 se validará antes de implementación.

