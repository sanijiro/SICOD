# Reglas de negocio

## Perfiles y visibilidad

| Operación | Generador | Administrador |
|---|---:|---:|
| Iniciar sesión | Sí | Sí |
| Generar documento | Sí | No |
| Consultar documentos del área vigente | Sí | Todas las áreas |
| Consultar documentos propios de áreas anteriores | Sí | Sí |
| Consultar documentos de áreas anteriores generados por otros | No | Sí |
| Inactivar documento propio | Sí | Sí |
| Inactivar documento ajeno | No | Sí |
| Administrar cuentas Generador, perfiles y áreas | No | Sí |
| Administrar cuentas Administrador | No | No |

La consulta del Generador se define por la unión de: documentos del área institucional vigente y documentos cuyo `created_by` sea el usuario. La autorización se calcula en RLS/RPC, no solo en la UI.

## Administración de usuarios

- Solo el Administrador puede crear cuentas de usuarios Generadores, consultar los usuarios registrados, asignar o modificar perfiles, asignar o modificar áreas y activar o desactivar cuentas.
- El Administrador puede consultar los usuarios registrados, pero no puede crear, modificar, activar ni desactivar cuentas Administrador mediante las funciones de gestión de usuarios.
- No existe registro público.
- Los Generadores no pueden crear cuentas ni modificar su propio perfil o área.
- Ningún usuario puede autoasignarse privilegios, cambiar su perfil para elevar permisos o asignarse un área.
- La desactivación es lógica: conserva el registro del usuario y no elimina sus documentos, inactivaciones ni eventos de auditoría.
- Una cuenta desactivada no podrá utilizar las funciones protegidas de SICOD. El mecanismo específico para impedir el inicio de sesión en Supabase Auth queda pendiente de confirmación técnica.
- Cada alta, activación, desactivación, cambio de perfil y cambio de área debe generar un evento de auditoría con actor, fecha, operación, usuario afectado y valores relevantes.
- El Administrador no puede generar documentos DEV.

## Documentos DEV

- Cada documento debe conservar una descripción o asunto como parte de su registro histórico.
- El número tiene formato `DEV-{CONSECUTIVO}-{AÑO}` y utiliza un consecutivo institucional general, independiente del área.
- El consecutivo es de longitud variable, inicia en 1 cada año y no se reutiliza.
- La inactivación conserva tanto el número DEV como la descripción original; solo cambia el estado y registra el motivo.
- El Administrador no puede generar documentos, aunque sí puede consultar e inactivar documentos autorizados.

## Consecutivo

- Formato: `DEV-{CONSECUTIVO}-{AÑO}`; sin ceros a la izquierda.
- Es institucional, no separado por área.
- Inicia en 1 cada año.
- Nunca se reutiliza; un documento inactivado conserva su número.
- El Administrador no genera.
- Solicitudes simultáneas deben recibir valores distintos mediante transacción, bloqueo o incremento atómico en PostgreSQL.
- El año debe proceder de la zona horaria institucional confirmada. Hasta esa confirmación, es una decisión pendiente; no debe mezclarse UTC y hora local.

## Inactivación

Solo se permite sobre un documento existente y activo. El motivo es obligatorio, debe conservarse junto con actor y fecha, y la operación no elimina ni renumera el documento. La longitud mínima/máxima del motivo queda pendiente de definir; el MVP debe al menos rechazar vacío o espacios.

## Auditoría

Se auditan inicio de operaciones relevantes, generación, consulta administrativa sensible, inactivación y cambios administrativos. Los eventos no deben ser editables por usuarios desde la API pública; su escritura se hará mediante funciones/triggers controlados.

