# SICOD – Fase 6.4: procedimientos de cuentas iniciales

Estos procedimientos están preparados para ejecución manual. No se ejecutaron durante esta fase.

## Estado confirmado localmente

- La aplicación utiliza `Supabase:PublishableKey`; la propiedad permanece vacía en los archivos locales.
- La Edge Function `admin-users` crea únicamente cuentas `GENERATOR` y requiere un Administrador activo.
- No se debe utilizar esa función para crear el primer Administrador.
- Las migraciones existentes definen `auth_user_id`, `profile_id`, `user_area_assignments.valid_to`, `areas.code` y `audit_events`.

## Paso 1: configurar la publishable key local

Introducir manualmente la clave pública del proyecto en ambos archivos, sin incluirla en commits si el repositorio debe permanecer sin configuración local:

- `src/SICOD.Web/wwwroot/appsettings.json`
- `src/SICOD.Web/wwwroot/appsettings.Development.json`

Usar la propiedad `PublishableKey`. Nunca colocar allí `service_role`, `sb_secret_...` ni otra clave administrativa.

## Paso 2: invitar la primera administradora

En Supabase Dashboard:

1. Abrir Authentication → Users.
2. Elegir Invite user.
3. Usar `sania.jimenez@cpic.cr`.
4. No establecer ni copiar una contraseña en el repositorio o en la aplicación.
5. Confirmar que la invitación creó una fila en `auth.users`.

No usar todavía `admin-users`: no existe un Administrador institucional que pueda autorizar esa llamada.

## Paso 3: registrar la administradora y el área

Abrir el archivo `supabase/bootstrap/20261215_sicod_initial_test_setup.sql`, revisar sus datos ficticios y ejecutarlo manualmente desde Supabase SQL Editor.

El script:

- crea o reactiva el área `ADM` / `Administrativa` sin duplicarla;
- busca el UUID real de `sania.jimenez@cpic.cr` en `auth.users`;
- valida que no exista ya en `app_users`;
- obtiene el perfil `ADMIN` existente;
- inserta `Valeria Rojas Méndez` con cédula `987654321`;
- no crea ninguna asignación de área;
- registra un evento de auditoría de bootstrap.

Si una validación falla, la transacción se detiene y no debe forzarse con cambios manuales.

## Paso 4: configurar y desplegar `admin-users`

Configurar desde Supabase Dashboard → Edge Functions → Secrets, únicamente en el entorno remoto:

- `SUPABASE_SERVICE_ROLE_KEY`: valor secreto del proyecto.

No guardar el valor en archivos, comandos visibles, Blazor, GitHub Pages ni Git. Supabase documenta la gestión de secretos de Edge Functions en [Edge Functions secrets](https://supabase.com/docs/guides/functions/secrets).

Con autorización explícita para desplegar:

```powershell
supabase functions deploy admin-users --project-ref zdqalqvrukdcljmgpons
```

El despliegue no forma parte de esta fase.

## Paso 5: crear la generadora

Después de que la administradora exista en Auth y `app_users`, y después de desplegar la función:

1. Iniciar sesión en SICOD como `sania.jimenez@cpic.cr`.
2. Invocar la operación administrativa `admin-users` con:

```json
{
  "email": "saniux@hotmail.com",
  "cedula": "123456789",
  "display_name": "Mariana Solís Vargas",
  "profile_code": "GENERATOR",
  "area_code": "ADM"
}
```

3. La función enviará la invitación Auth, creará `app_users`, asignará el área vigente y registrará auditoría.

No enviar `profile_code = ADMIN`; la función lo rechaza. No crear `pablo.betrano@cpic.cr` ni `pablobetrano@gmail.com` en esta fase.

## Checklist posterior

- [ ] Área `ADM` existe y está activa.
- [ ] `sania.jimenez@cpic.cr` existe en `auth.users`.
- [ ] La administradora existe en `app_users` con perfil `ADMIN` y está activa.
- [ ] La administradora no tiene fila en `user_area_assignments`.
- [ ] `admin-users` está desplegada con secretos server-side.
- [ ] `saniux@hotmail.com` existe en `auth.users`.
- [ ] La generadora existe en `app_users` con perfil `GENERATOR` y está activa.
- [ ] La generadora tiene una asignación vigente a `ADM` (`valid_to IS NULL`).
- [ ] Login de la administradora funciona.
- [ ] Login de la generadora funciona.
- [ ] La sesión se recupera al recargar y logout la elimina.
- [ ] La administradora ve usuarios y áreas, pero no generación.
- [ ] La generadora puede consultar/generar documentos, pero no administrar usuarios.
- [ ] Un usuario Auth sin `app_users` activo no puede entrar a SICOD.
