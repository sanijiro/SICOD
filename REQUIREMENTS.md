# Requisitos del sistema

## Objetivo y alcance del MVP

SICOD permitirá a usuarios autorizados generar y controlar números de documentos de devengo relacionados con mantenimientos, aplicando permisos por perfil y área. El MVP cubre autenticación, administración básica de usuarios/perfiles/áreas, generación segura del consecutivo institucional, consulta, inactivación, reportes básicos y auditoría.

## Requisitos funcionales

| ID | Requisito | Prioridad |
|---|---|---|
| RF-01 | Iniciar y cerrar sesión mediante Supabase Auth. | MVP |
| RF-02 | Permitir al Administrador crear y administrar cuentas Generador, consultar usuarios, asignar/modificar perfiles y áreas, y activar/desactivar cuentas lógicamente. No puede administrar cuentas Administrador. | MVP |
| RF-03 | Generar un documento con descripción o asunto, consecutivo institucional único y formato `DEV-{consecutivo}-{año}`. | MVP |
| RF-04 | Consultar documentos visibles según perfil, área actual e historial de autoría. | MVP |
| RF-05 | Inactivar un documento indicando obligatoriamente el motivo, conservando el número DEV y la descripción original. | MVP |
| RF-06 | Permitir al administrador consultar documentos de todas las áreas. | MVP |
| RF-07 | Permitir reportes operativos de documentos y estados con filtros básicos. | MVP |
| RF-08 | Registrar auditoría de operaciones relevantes, incluyendo actor, fecha, acción y referencia. | MVP |
| RF-09 | Garantizar permisos en cliente, API/RLS y funciones PostgreSQL; la interfaz no será el único control. | MVP |

## Alcance confirmado de la administración de usuarios

El Administrador será responsable de la gestión de usuarios de SICOD. Las operaciones administrativas confirmadas para el MVP son:

| Operación | Estado | Alcance documentado |
|---|---|---|
| Consultar usuarios registrados y su estado | Confirmada | El Administrador puede consultar los usuarios de SICOD. |
| Crear cuentas de usuarios Generadores | Confirmada | No existe registro público; la creación debe ejecutarse mediante un mecanismo seguro compatible con Supabase Auth. |
| Asignar y modificar perfiles autorizados | Confirmada | El Administrador puede asignar/modificar perfiles; no existe autoelevación. |
| Asignar y modificar áreas | Confirmada | El cambio conserva el historial y respeta las restricciones temporales de `DATABASE.md`. |
| Activar y desactivar cuentas | Confirmada | La desactivación es lógica; no elimina al usuario ni sus documentos históricos. |

Los Generadores no pueden crear cuentas ni modificar sus propios perfiles o áreas. No existe registro público y ningún usuario puede autoasignarse privilegios. El Administrador puede consultar los usuarios registrados, pero solo puede administrar cuentas Generador; no puede crear, modificar, activar ni desactivar cuentas Administrador. Los cambios administrativos deben registrarse en auditoría. El Administrador no puede generar documentos DEV.

## Requisitos no funcionales

- **Seguridad:** mínimo privilegio, RLS, sesiones manejadas por Auth, no exponer `service_role`, y validación server-side.
- **Integridad:** claves primarias/foráneas, restricciones de estado, unicidad del número y transacción atómica para el consecutivo.
- **Disponibilidad:** publicación pública mediante archivos estáticos y servicios gratuitos compatibles, reconociendo sus límites.
- **Usabilidad:** Bootstrap 5 más CSS propio, diseño responsive, mensajes de error claros y navegación consistente.
- **Accesibilidad:** HTML semántico, etiquetas de formularios, foco visible, contraste adecuado y no depender solo del color.
- **Mantenibilidad:** componentes reutilizables, separación UI/servicios/modelos, documentación y CI/CD.
- **Trazabilidad:** toda operación crítica debe poder relacionarse con un usuario y una fecha.

## Fuera del MVP

Notificaciones, flujos de aprobación, firma digital, integración contable, carga de adjuntos, analítica avanzada, multiinstitución y aplicación móvil quedan como mejoras futuras.

## Ambigüedades pendientes

1. **Año del consecutivo:** debe confirmarse si se calcula con la zona horaria institucional, UTC u otra fuente. Recomendación: usar `America/Costa_Rica` de forma consistente, pero requiere aprobación como regla de datos.
2. **Descripción del documento:** la obligatoriedad está confirmada; deben aprobarse la longitud mínima/máxima y si el nombre oficial será “descripción” o “asunto”. Afecta el `CHECK`, índices y validaciones.
3. **Fechas del historial:** debe definirse si `valid_from`/`valid_to` serán `date` o `timestamptz`. Recomendación: `timestamptz` si los cambios pueden ocurrir durante el día; `date` si el negocio opera por días completos.
4. **Motivo de inactivación:** deben aprobarse longitud mínima y máxima. Recomendación pendiente: texto obligatorio con límites explícitos para evitar entradas vacías o excesivas.
5. **Cuentas desactivadas:** debe confirmarse el mecanismo de Supabase Auth para impedir nuevos accesos y gestionar sesiones existentes. La recomendación es combinar estado lógico en `app_users` con bloqueo server-side de Auth.
6. **Áreas:** debe definirse si el Administrador puede crear, editar, activar y desactivar áreas del catálogo, y qué ocurre con áreas históricas. Recomendación: baja lógica y prohibición de eliminar áreas referenciadas.
7. **Auditoría:** debe definirse el formato de `metadata`, eventos obligatorios y período de retención. Recomendación: JSONB controlado, escritura inmutable y retención aprobada institucionalmente.
8. **Edge Function:** debe confirmarse su proyecto, despliegue, autorización y almacenamiento del secreto administrativo. Recomendación: validar JWT y perfil antes de usar la API Admin de Supabase Auth; nunca usar `service_role` en el cliente.
9. **Datos adicionales del DEV:** deben confirmarse otros campos del mantenimiento o documento. Hasta entonces, el MVP solo incorpora la descripción/asunto confirmada.

## Criterios de aceptación académicos y del MVP

| ID | Criterio verificable | Evidencia esperada |
|---|---|---|
| CA-01 | Existen al menos ocho tablas propias de SICOD; las tablas internas de Supabase Auth no se cuentan. | Modelo y catálogo de `DATABASE.md`; validación del esquema en la fase de implementación. |
| CA-02 | Las tablas propias tienen llaves primarias, llaves foráneas e integridad referencial. | Diagrama ER, restricciones del esquema y pruebas de integridad. |
| CA-03 | Cada tabla propuesta es utilizada realmente por una funcionalidad de la aplicación. | Matriz tabla-módulo y recorrido funcional documentado; no existen tablas de relleno. |
| CA-04 | La navegación es funcional: enlaces, menús y rutas conducen a las funciones autorizadas. | Prueba manual de navegación sin enlaces rotos y evidencia de rutas principales. |
| CA-05 | La URL pública puede abrirse sin permisos especiales. | URL de GitHub Pages accesible en una ventana no autenticada. |
| CA-06 | El inicio y cierre de sesión funcionan mediante Supabase Auth. | Pruebas exitosas y fallidas con mensajes adecuados, expiración/cierre comprobados. |
| CA-07 | Existen credenciales ficticias y aisladas para Generador y Administrador. | Cuentas de demostración documentadas fuera de secretos reales y prueba de ambos perfiles. |
| CA-08 | Se verifican permisos y seguridad, incluyendo accesos permitidos y denegados. | Pruebas de RLS/RPC con ambos perfiles, intento de escalada, generación concurrente e inactivación autorizada. |

