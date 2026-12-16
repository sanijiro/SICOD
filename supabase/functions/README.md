# Edge Functions administrativas

## `admin-users`

`admin-users` crea una cuenta Auth mediante invitación y registra el usuario institucional, el perfil GENERATOR y su área vigente. Requiere un JWT de un Administrador activo y usa `SUPABASE_SERVICE_ROLE_KEY` únicamente dentro del runtime de la Edge Function.

Por seguridad, el endpoint rechaza `profile_code = ADMIN`. La creación del primer Administrador requiere un procedimiento de bootstrap separado, aprobado explícitamente, porque no existe todavía un Administrador autenticado que pueda autorizarla.

## Configuración local

No guardar secretos en este repositorio. Para pruebas locales, configurar los secretos mediante el mecanismo de Supabase CLI o el entorno del runtime:

- `SUPABASE_URL`
- `SUPABASE_SERVICE_ROLE_KEY`

No copiar `SUPABASE_SERVICE_ROLE_KEY` a Blazor, `appsettings.json`, archivos `.razor`, GitHub Pages ni el repositorio.

## Despliegue pendiente de autorización

Desde la raíz, después de aprobar el despliegue y configurar los secretos:

```powershell
supabase functions deploy admin-users --project-ref zdqalqvrukdcljmgpons
```

Este comando no se ejecutó en esta fase.
