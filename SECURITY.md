# Seguridad

## Modelo de confianza

Blazor WebAssembly se ejecuta en un navegador controlado por el usuario. Todo código, configuración pública y clave `anon` puede inspeccionarse. El cliente solo mejora la experiencia; la base de datos debe ser la autoridad final.

## Autenticación

Supabase Auth gestionará alta/configuración de cuentas, inicio y cierre de sesión, expiración y renovación de tokens. Las cuentas de demo serán ficticias, aisladas y con datos no sensibles. No se publicarán contraseñas reales, JWT de servicio ni claves de Supabase con privilegios administrativos.

## Autorización

- `app_users` vincula el sujeto autenticado con perfil y estado.
- RLS restringe filas por usuario, perfil y área vigente/histórica.
- El cliente oculta opciones no permitidas, pero cada REST/RPC vuelve a validar permisos.
- Las funciones `generate_document` e `inactivate_document` serán `SECURITY DEFINER` solo si es necesario, con `search_path` seguro, validación explícita del actor y privilegio mínimo.
- No se permitirá que el cliente escriba directamente `created_by`, `sequence_value`, `status`, auditoría o motivos de otro actor.

## Administración de usuarios

El Administrador es la única autoridad de SICOD para consultar usuarios, crear cuentas Generador, activar/desactivar cuentas Generador, asignar o modificar perfiles y asignar o modificar áreas de Generadores. No existe registro público. El Administrador puede consultar los usuarios registrados, pero no puede crear, activar, desactivar ni modificar cuentas Administrador. Los Generadores no pueden crear cuentas ni modificar sus propios perfiles o áreas, y ningún usuario puede autoasignarse privilegios.

La administración de cuentas Auth no puede realizarse con la clave pública `anon` desde Blazor WebAssembly. La interfaz enviará la solicitud autenticada del Administrador a una Supabase Edge Function protegida. Esa función validará el JWT, el perfil Administrador, el estado activo del actor y que la cuenta objetivo sea Generador; rechazará cualquier intento de administrar otra cuenta Administrador. Luego llamará a la API administrativa de Supabase Auth con el secreto almacenado en variables seguras y sincronizará el registro de `app_users`. La `service_role` nunca se incluirá en Blazor WebAssembly, el navegador, el repositorio ni los artefactos de GitHub Pages.

La desactivación será lógica: `app_users.is_active` se marcará como falso y se bloqueará el uso de funciones protegidas; no se eliminará la identidad Auth ni la información histórica. El mecanismo exacto para impedir el inicio de sesión de una cuenta desactivada —por ejemplo, una capacidad de bloqueo de Supabase Auth— queda pendiente de confirmación técnica, pero no podrá sustituirse por una simple validación visual.

Las operaciones sobre `app_users` tampoco deben permitir autoactivación, autoelevación de perfil ni asignación arbitraria de áreas. Toda creación, activación, desactivación o cambio administrativo deberá verificar autorización tanto en RLS como en la Edge Function/RPC privilegiada, registrar actor, fecha, operación, usuario afectado y valores modificados, y rechazar objetivos con perfil Administrador. Ocultar opciones en Blazor no sustituye estos controles. El Administrador no tendrá permiso para generar documentos DEV.

## Controles de datos

HTTPS, validación de entradas, consultas paginadas, restricciones SQL, números únicos, transacciones y políticas de no borrado para documentos/auditoría. Los mensajes al usuario no deben revelar detalles internos de la base de datos.

## Riesgos y mitigaciones

| Riesgo | Mitigación |
|---|---|
| Manipulación del cliente | RLS y RPC server-side. |
| Exposición de secretos | Solo `anon` pública; secretos en GitHub Actions/Supabase, nunca en repositorio. |
| Duplicados por concurrencia | Contador anual atómico y constraint único. |
| Escalada de privilegios | Perfil en datos protegidos, políticas por JWT/tabla y pruebas negativas. |
| Administración indebida de cuentas Administrador | RLS y Edge Function rechazan objetivos con perfil `ADMIN`; pruebas negativas obligatorias. |
| Alteración de auditoría | Escritura controlada; sin UPDATE/DELETE para usuarios. |
| Robo de sesión | HTTPS, expiración/renovación, logout y no persistir secretos innecesarios. |
| Consulta excesiva | RLS, paginación y límites de reportes. |

La configuración final debe incluir revisión de políticas, pruebas con Generador y Administrador y rotación de secretos si ocurriera una exposición.

