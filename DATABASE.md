# Modelo relacional consolidado propuesto

El modelo propone nueve tablas propias de SICOD, todas relacionadas y utilizadas por módulos del MVP. `auth.users` y las demás tablas internas del esquema `auth` pertenecen a Supabase y no se cuentan dentro del mínimo académico.

```mermaid
erDiagram
  areas ||--o{ user_area_assignments : tiene
  app_users ||--o{ user_area_assignments : posee
  profiles ||--o{ app_users : clasifica
  app_users ||--o{ documents : genera
  areas ||--o{ documents : pertenece
  document_statuses ||--o{ documents : clasifica
  documents ||--o| document_inactivations : recibe
  app_users ||--o{ document_inactivations : ejecuta
  app_users ||--o{ audit_events : causa
  areas ||--o{ audit_events : contextualiza

  areas {
    uuid id PK
    text code UK
    text name UK
    boolean is_active
    timestamptz created_at
  }
  profiles {
    uuid id PK
    text code UK
    text name UK
    timestamptz created_at
  }
  app_users {
    uuid id PK
    uuid auth_user_id FK
    text cedula UK
    text display_name
    uuid profile_id FK
    boolean is_active
    timestamptz created_at
    timestamptz updated_at
  }
  user_area_assignments {
    uuid id PK
    uuid user_id FK
    uuid area_id FK
    date valid_from
    date valid_to
    timestamptz created_at
  }
  annual_counters {
    smallint year PK
    bigint last_value
  }
  documents {
    uuid id PK
    text number UK
    bigint sequence_value
    smallint document_year
    varchar description
    uuid area_id FK
    uuid created_by FK
    uuid status FK
    timestamptz created_at
  }
  document_statuses {
    uuid id PK
    text code UK
    text name UK
    timestamptz created_at
  }
  document_inactivations {
    uuid id PK
    uuid document_id FK UK
    uuid inactivated_by FK
    varchar reason
    timestamptz created_at
  }
  audit_events {
    uuid id PK
    uuid actor_user_id FK
    text action
    text entity_type
    uuid entity_id
    uuid area_id FK
    jsonb metadata
    timestamptz created_at
  }
```

El diagrama representa únicamente claves foráneas reales. `annual_counters.year` no es FK de `documents`: la RPC utiliza ambos valores para construir el número DEV, pero la integridad se garantiza mediante la lógica transaccional y las restricciones únicas. `audit_events.entity_id` es una referencia polimórfica condicionada por `entity_type` y no tiene FK hacia `documents` ni hacia otra entidad.

## Diagrama entidad-relación detallado

La siguiente representación conserva las nueve tablas propias y muestra todos sus campos del esquema remoto. `PK` identifica clave primaria, `FK` clave foránea y `UK` una columna con restricción `UNIQUE`. `auth_users` representa únicamente la tabla externa `auth.users` de Supabase.

```mermaid
erDiagram
  areas ||--o{ user_area_assignments : "area_id"
  areas ||--o{ documents : "area_id"
  areas ||--o{ audit_events : "area_id"
  profiles ||--o{ app_users : "profile_id"
  app_users ||--o{ user_area_assignments : "user_id"
  app_users ||--o{ documents : "created_by"
  app_users ||--o{ document_inactivations : "inactivated_by"
  app_users o|--o{ audit_events : "actor_user_id"
  auth_users ||--o| app_users : "auth_user_id"
  document_statuses ||--o{ documents : "status"
  documents ||--o| document_inactivations : "document_id"

  areas {
    uuid id PK
    text code UK
    text name UK
    boolean is_active
    timestamptz created_at
  }
  profiles {
    uuid id PK
    text code UK
    text name UK
    timestamptz created_at
  }
  app_users {
    uuid id PK
    uuid auth_user_id FK UK
    text cedula UK
    text display_name
    uuid profile_id FK
    boolean is_active
    timestamptz created_at
    timestamptz updated_at
  }
  user_area_assignments {
    uuid id PK
    uuid user_id FK
    uuid area_id FK
    date valid_from
    date valid_to
    timestamptz created_at
  }
  annual_counters {
    smallint year PK
    bigint last_value
  }
  documents {
    uuid id PK
    text number UK
    bigint sequence_value
    smallint document_year
    varchar_500 description
    uuid area_id FK
    uuid created_by FK
    uuid status FK
    timestamptz created_at
  }
  document_inactivations {
    uuid id PK
    uuid document_id FK UK
    uuid inactivated_by FK
    varchar_1000 reason
    timestamptz created_at
  }
  audit_events {
    uuid id PK
    uuid actor_user_id FK
    text action
    text entity_type
    uuid entity_id
    uuid area_id FK
    jsonb metadata
    timestamptz created_at
  }
  document_statuses {
    uuid id PK
    text code UK
    text name UK
    timestamptz created_at
  }
  auth_users {
    uuid id PK "Supabase Auth externo"
  }
```

`annual_counters` no tiene FK hacia `documents`. `audit_events.entity_id` tampoco tiene FK: es una referencia polimórfica determinada por `entity_type`. No existen claves foráneas compuestas en las nueve tablas; `(document_year, sequence_value)` es una restricción `UNIQUE` compuesta, no una FK.

## Tablas y relaciones

| Tabla | Propósito y campos principales | Relaciones / uso |
|---|---|---|
| `areas` | Catálogo institucional: `id`, `name`, `code`, `is_active`. | Asignaciones, documentos y auditoría. |
| `profiles` | Perfiles autorizados: `id`, `code` (`GENERATOR`, `ADMIN`), `name`. | Un perfil de aplicación por usuario. |
| `app_users` | Datos de aplicación vinculados a Auth: `id` UUID, `auth_user_id`, `cedula`, `display_name`, `profile_id`, `is_active`. | Perfil, autoría, administración de cuentas Generador, inactivaciones y auditoría. La cédula es única y no sustituye la PK UUID. |
| `user_area_assignments` | Historial de pertenencia: `id`, `user_id`, `area_id`, `valid_from`, `valid_to`. `valid_to` será exclusivo; `NULL` representa la asignación vigente. | Conserva el área histórica para aplicar visibilidad correctamente. |
| `annual_counters` | Secuencia por año: `year`, `last_value`. | Una fila por año; se actualiza atómicamente por RPC. |
| `documents` | Documento: `id`, `number`, `description`, `sequence_value`, `document_year`, `area_id`, `created_by`, `status`, `created_at`. | Área, autor, descripción histórica, estado y consecutivo; número único. |
| `document_inactivations` | Motivo y acto de inactivar: `id`, `document_id`, `inactivated_by`, `reason`, `created_at`. | Una inactivación por documento en el MVP. |
| `audit_events` | Trazabilidad: `id`, `actor_user_id`, `action`, `entity_type`, `entity_id`, `area_id`, `metadata`, `created_at`. | Referencia a actor y contexto. |
| `document_statuses` | Catálogo de estados, por ejemplo `ACTIVE` e `INACTIVE`: `code`, `name`. | FK desde `documents`; evita estados libres. |

El catálogo de estados es una entidad funcional porque centraliza los valores permitidos por el módulo de documentos. No se proponen tablas únicamente para alcanzar la cantidad mínima.

## Integridad y operaciones críticas

- PK UUID para entidades y PK compuesta o año único para `annual_counters`.
- FKs con acciones controladas; no borrar documentos ni auditoría físicamente.
- `app_users.auth_user_id` UNIQUE y `app_users.cedula` UNIQUE. La cédula identifica a la persona, pero la PK técnica sigue siendo UUID.
- `profiles.code` UNIQUE, `areas.code` UNIQUE y `document_statuses.code` UNIQUE.
- `documents.number` UNIQUE y `document_year + sequence_value` UNIQUE.
- `documents.description` será obligatoria mediante `NOT NULL`; su longitud queda pendiente de aprobación y deberá reforzarse con `CHECK` cuando se defina.
- `document_inactivations.document_id` UNIQUE para permitir una sola inactivación por documento en el MVP.
- Índices sobre `documents.created_by`, `documents.area_id`, `documents.status`, `documents.document_year`, `documents.created_at`, `user_area_assignments.user_id` y los campos usados en consultas RLS.
- RPC transaccional `generate_document` valida que el actor sea Generador, obtiene el área vigente, bloquea/actualiza el contador del año y crea documento y auditoría atomizados.
- Inactivación mediante RPC que valida rol, autoría o privilegio administrativo, motivo no vacío, estado activo y registra inactivación/auditoría.
- Las políticas RLS se diseñarán antes de las pantallas y se probarán con ambos perfiles.
- `app_users.is_active` debe conservar el registro y bloquear el uso de funciones protegidas cuando sea falso; no se eliminarán usuarios ni sus documentos históricos.
- La creación, activación, desactivación y cambios administrativos de usuarios, perfiles o áreas deben quedar registrados en `audit_events`, con actor y usuario afectado.

La descripción y el número DEV son parte del registro histórico. La inactivación solo cambia el estado y crea su registro de motivo; no elimina ni modifica el número ni la descripción original.

## Integridad del consecutivo

- El consecutivo es institucional y no depende de `area_id`.
- `annual_counters.year` identifica una única secuencia anual.
- La generación debe incrementar el contador y crear el documento en una misma transacción.
- La combinación `document_year + sequence_value` y el campo `number` impiden duplicados.
- La inactivación no libera ni reutiliza el valor consumido.
- El formato persistido debe ser `DEV-{CONSECUTIVO}-{AÑO}`, sin ceros a la izquierda.

## Distinción frente a Supabase Auth

`auth.users` administra la identidad y credenciales mediante Supabase Auth. `app_users` es una tabla propia de SICOD que contiene únicamente datos de aplicación, incluyendo cédula, perfil, estado y relación funcional con áreas. La PK UUID de `app_users` y `auth_user_id` deben relacionarse de forma controlada; la cédula no será utilizada como FK ni como sustituto de la identidad técnica.

## RLS propuesta para las nueve tablas

Todas las tablas propias deben tener Row Level Security habilitado antes de exponerlas mediante la Data API.

| Tabla | Lectura propuesta | Escritura propuesta |
|---|---|---|
| `areas` | Usuarios autenticados según necesidad operativa; Administrador puede consultar el catálogo. | Solo operación administrativa aprobada; no escritura directa del cliente. |
| `profiles` | Lectura controlada de perfiles autorizados. | Solo operación administrativa; nunca autoasignación. |
| `app_users` | Usuario sobre sí mismo; Administrador puede consultar los usuarios registrados. | Solo Edge Function/RPC para cambios; el Administrador no puede modificar cuentas Administrador. |
| `user_area_assignments` | Usuario sobre su historial; Administrador sobre asignaciones de Generadores. | Solo función transaccional administrativa. |
| `annual_counters` | Sin lectura directa para el cliente. | Solo `generate_document`. |
| `documents` | Generador: área vigente y documentos propios históricos; Administrador: todas las áreas. | Solo `generate_document` y funciones autorizadas. El Administrador no inserta documentos. |
| `document_inactivations` | Propios para Generador; todos para Administrador. | Solo `inactivate_document`. Sin UPDATE/DELETE. |
| `audit_events` | Acceso administrativo según alcance aprobado. | Solo funciones/triggers controlados. Sin UPDATE/DELETE. |
| `document_statuses` | Lectura para usuarios autenticados. | Solo migración o administración interna; sin escritura del cliente. |

Las políticas deben verificar `auth.uid()`, la existencia de `app_users`, `is_active`, el perfil y el área aplicable. Ocultar opciones en Blazor no sustituye las políticas RLS ni las validaciones de las funciones privilegiadas.

## Decisiones pendientes de base de datos

1. **Descripción de `documents`:** su obligatoriedad está confirmada; deben definirse la longitud mínima/máxima y si el nombre oficial será `description` o `subject`. Recomendación: `description NOT NULL` con límites explícitos.
2. **Motivo de inactivación:** confirmar límites de longitud y si debe conservarse texto adicional estructurado. Recomendación: texto obligatorio, acotado y sin permitir espacios como único contenido.
3. **Fechas de asignación:** decidir `date` frente a `timestamptz`. Recomendación: `timestamptz` si se requiere precisión de cambios; intervalos semiabiertos para evitar solapamientos.
4. **Acceso de usuarios desactivados:** confirmar si se bloqueará Auth, se invalidarán sesiones existentes o se aplicarán ambos controles. Recomendación: bloqueo de Auth más verificación de `app_users.is_active` en RLS/RPC.
5. **Catálogo de áreas:** definir si se podrán crear, editar, activar y desactivar áreas, y qué roles podrán hacerlo. Recomendación: baja lógica y prohibición de eliminar áreas referenciadas.
6. **Auditoría:** definir JSONB de `metadata`, acciones obligatorias y retención. Recomendación: esquema controlado, eventos inmutables y retención aprobada.
7. **Edge Function administrativa:** aprobar despliegue, autorización, gestión de secretos y rotación. Recomendación: función protegida por JWT, objetivo limitado a Generadores y `service_role` únicamente en secretos server-side.
8. **Datos adicionales del documento DEV:** confirmar si se necesitarán campos del mantenimiento además de la descripción. No se agregan columnas hasta recibir autorización.

## Restricciones de `user_area_assignments`

La tabla representa períodos de pertenencia, no solo el área actual. Se documentan las siguientes restricciones para la implementación futura:

- `user_id`, `area_id` y `valid_from` son obligatorios; `valid_to` puede ser `NULL` únicamente para la asignación vigente.
- `valid_to` debe ser posterior a `valid_from`. Se recomienda representar el período como intervalo semiabierto `[valid_from, valid_to)`, de modo que una nueva asignación pueda iniciar exactamente cuando termina la anterior sin solapamiento.
- Debe existir como máximo una fila por usuario con `valid_to IS NULL`. Esto garantiza una sola asignación vigente por usuario.
- Para cada usuario, ningún par de períodos puede solaparse. La protección debe implementarse en PostgreSQL mediante una restricción de exclusión sobre un rango de fechas/tiempo por usuario, además de la unicidad parcial de la asignación abierta. La validación de la interfaz no es suficiente.
- Los cambios de área se conservan insertando el nuevo período y cerrando el anterior; no se deben sobrescribir ni eliminar asignaciones históricas que ya hayan sido utilizadas.
- La operación de cambio de área debe ser atómica: cerrar la asignación anterior y crear la nueva en una misma transacción, verificando que el actor tenga autorización.

## Verificación remota y uso comprobado

Se consultó el esquema remoto del proyecto Supabase `zdqalqvrukdcljmgpons` en modo de solo lectura. Las nueve tablas existen en `public` y todas reportan RLS habilitado. Las columnas, claves primarias y claves foráneas observadas coinciden con `20261215065516_sicod_initial_schema.sql`.

La consulta remota reportó, en el momento de la verificación, 4 áreas, 2 perfiles, 4 usuarios institucionales, 4 asignaciones, 1 contador anual, 9 documentos, 4 inactivaciones y 19 eventos de auditoría. `document_statuses` reportó 2 filas. Estos conteos son informativos y pueden cambiar con el uso normal.

| Tabla | Evidencia de uso en SICOD |
|---|---|
| `areas` | `AdminUserService`, `DocumentService`, `SupabaseAuthService`, `AdminAreasReal`, `AdminUserCreate`, `admin-users` y `admin-areas`; catálogo, asignaciones, documentos y reportes. |
| `profiles` | `SupabaseAuthService`, `AdminUserService`, `admin-users` y `admin-areas`; autorización de `GENERATOR` y `ADMIN`. |
| `app_users` | `SupabaseAuthService`, `AdminUserService`, `admin-users`, `admin-areas` y las dos RPC; sesión institucional, autores y actores. |
| `user_area_assignments` | `SupabaseAuthService`, `AdminUserService`, `admin-users`, `generate_document` y RLS; área vigente e historial. |
| `annual_counters` | `generate_document(text)`; contador anual atómico y no reutilizable. |
| `documents` | `DocumentService`, `DocumentsReal`, `DashboardReal`, `ReportsReal`, `InactivateDocumentReal` y ambas RPC. |
| `document_inactivations` | `inactivate_document(uuid,text)` y las consultas de documentos inactivos. |
| `audit_events` | Ambas RPC y las Edge Functions administrativas; trazabilidad de generación, inactivación y administración. |
| `document_statuses` | `SupabaseModels`, `DocumentService`, `DocumentsReal`, reportes y ambas RPC; estados `ACTIVE` e `INACTIVE`. |

La verificación no ejecutó migraciones ni escrituras remotas. `auth.users` se identificó únicamente como referencia externa mediante `app_users.auth_user_id`; sus tablas internas no forman parte del ERD propio.

## Consistencia del área en los documentos

`documents.area_id` debe guardar el área efectiva en el momento de generación y tener una FK hacia `areas`. No debe calcularse posteriormente desde la asignación actual del usuario, porque eso rompería la trazabilidad cuando el usuario cambie de área.

La RPC de generación debe obtener la asignación vigente del Generador dentro de la transacción, copiar su `area_id` al documento y rechazar la operación si no existe exactamente una asignación vigente. Además, `created_at`/`document_year` debe corresponder al período vigente según la zona horaria institucional pendiente de confirmar. La consistencia temporal entre el documento y `user_area_assignments` deberá reforzarse en la función o trigger de base de datos, ya que una FK simple no puede validar por sí sola un intervalo histórico.

El historial permite que un Generador siga consultando sus propios documentos después de cambiar de área, mientras que el filtro RLS puede distinguirlos de documentos de su área anterior creados por otros usuarios. Los documentos no deben cambiar de área como consecuencia de una reasignación.

