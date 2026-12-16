# SICOD — Fase 1: Análisis de requerimientos y arquitectura

Actúa como arquitecto de software y analista de sistemas.

Vamos a desarrollar un MVP (Producto Mínimo Viable) de una aplicación web denominada SICOD (Sistema de Control de Documentos de Devengo), como proyecto académico.

El desarrollo debe cumplir con los requisitos de la asignación académica, cuyo objetivo es diseñar, desarrollar y desplegar un MVP funcional que resuelva una necesidad de un sector profesional, integrando herramientas de Inteligencia Artificial en el proceso de desarrollo.

En esta primera fase NO debes desarrollar código funcional ni crear todavía la base de datos. Tu tarea consiste en analizar los requerimientos y establecer la especificación técnica, funcional y arquitectónica del proyecto.

## 1. Objetivo del sistema

SICOD permitirá gestionar la generación, consulta, control e inactivación de números de documentos de devengo dirigidos al área financiera, relacionados con mantenimientos.

El objetivo del MVP es implementar las funcionalidades esenciales para demostrar el funcionamiento del sistema, su seguridad y el cumplimiento de las reglas de negocio establecidas.

Las funcionalidades complementarias deberán identificarse y documentarse como posibles mejoras para futuras versiones, sin incorporarlas al alcance inicial sin autorización.

## 2. Requerimientos funcionales

El sistema debe contemplar:

- Inicio de sesión.
- Administración de perfiles y permisos.
- Asociación de usuarios con áreas institucionales.
- Generación de números de documentos.
- Consulta de documentos generados.
- Inactivación de documentos.
- Consulta de información de todas las áreas por parte del administrador.
- Reportes.
- Registro de auditoría de operaciones.

Identificar los módulos necesarios para implementar estas funcionalidades y establecer sus dependencias.

## 3. Perfiles y permisos

### Generador

- Puede iniciar sesión.
- Puede generar documentos.
- Puede consultar los documentos de su área institucional actual.
- Puede consultar los documentos que haya registrado personalmente, aunque posteriormente cambie de área institucional.
- Si cambia de área, no puede consultar los documentos de su área anterior que hayan sido generados por otros usuarios.
- Puede inactivar únicamente documentos generados por él.
- Debe indicar obligatoriamente el motivo de inactivación.
- No puede administrar usuarios ni perfiles.

### Administrador

- Puede iniciar sesión.
- No puede generar documentos.
- Puede consultar documentos de todas las áreas.
- Puede inactivar documentos de cualquier área.
- Debe indicar obligatoriamente el motivo de inactivación.
- Tiene acceso a las funciones administrativas autorizadas.

La autorización debe garantizarse tanto en la interfaz como en la base de datos, mediante los mecanismos de seguridad correspondientes.

No confiar exclusivamente en las validaciones realizadas en el navegador.

## 4. Reglas del consecutivo

El formato será:

DEV-{CONSECUTIVO}-{AÑO}

Ejemplos:

DEV-1-2026

DEV-2-2026

DEV-15-2026

Reglas:

- El consecutivo es general para toda la institución.
- No debe existir un consecutivo independiente por área.
- La longitud del número será variable, sin completar con ceros.
- El consecutivo inicia nuevamente en 1 cada año.
- Los números generados no pueden reutilizarse.
- Los documentos inactivados conservan su número.
- El administrador no puede generar documentos.
- La generación debe garantizar que no existan duplicados ante solicitudes simultáneas.

Identificar cualquier ambigüedad relacionada con el año utilizado para generar el consecutivo y documentarla como decisión pendiente si no puede determinarse a partir de los requerimientos.

## 5. Requisitos académicos obligatorios

El proyecto debe cumplir con las siguientes condiciones de la asignación:

### 5.1. Utilización de Inteligencia Artificial

- Utilizar Codex como asistente de Inteligencia Artificial durante el desarrollo.
- Mantener una metodología de trabajo por fases.
- Documentar las decisiones técnicas y los resultados de las implementaciones.
- Utilizar Codex para apoyar la generación, revisión y corrección del código.

### 5.2. Arquitectura de datos

La base de datos debe contar con un mínimo de OCHO tablas propias del sistema.

Las tablas deben:

- Estar relacionadas entre sí.
- Tener llaves primarias y foráneas.
- Mantener integridad referencial.
- Responder a necesidades reales de SICOD.
- Ser utilizadas efectivamente por la aplicación.

No contar las tablas internas de Supabase Auth como parte del mínimo de ocho tablas propias.

Identificar y proponer las entidades necesarias durante esta fase.

Como punto de partida, evaluar las siguientes entidades:

- Áreas institucionales.
- Perfiles.
- Usuarios y sus datos de aplicación.
- Asignaciones o historial de áreas de usuarios, si resulta necesario.
- Documentos.
- Control anual de consecutivos.
- Inactivaciones.
- Auditoría.

Esta propuesta no es una estructura definitiva. Analizar las relaciones y determinar si se necesitan entidades adicionales.

No crear tablas únicamente para cumplir con la cantidad mínima.

Documentar el propósito de cada tabla, sus principales campos, relaciones y funcionalidades de SICOD que la utilizarán.

El modelo definitivo deberá garantizar al menos ocho tablas propias relacionadas y utilizadas realmente por la aplicación.

### 5.3. Despliegue

La aplicación deberá quedar publicada en Internet mediante una plataforma de alojamiento compatible con la arquitectura seleccionada.

Se utilizará inicialmente:

- GitHub como repositorio del código fuente.
- GitHub Pages como plataforma de publicación.
- GitHub Actions para automatizar la compilación y el despliegue.

Evaluar la compatibilidad de Blazor WebAssembly con GitHub Pages, incluyendo rutas, archivos estáticos, autenticación y conexión con Supabase.

Identificar posibles limitaciones y alternativas gratuitas si alguna funcionalidad no puede implementarse correctamente en la plataforma seleccionada.

### 5.4. Calidad y accesibilidad del MVP

La aplicación publicada deberá cumplir con:

**Navegable:**
- Los enlaces deben funcionar.
- Los menús deben permitir acceder a las funcionalidades correspondientes.
- La navegación debe ser coherente y consistente.

**Funcional:**
- Debe cumplir con el propósito principal de SICOD.
- Debe permitir ejecutar las operaciones esenciales.
- Debe respetar las reglas de negocio y los permisos.

**Accesible:**
- La URL pública debe poder visitarse sin permisos especiales.
- La aplicación podrá requerir autenticación para utilizar sus funcionalidades internas.
- Deben existir credenciales de prueba para facilitar la evaluación académica.
- Las credenciales de demostración deberán documentarse en el repositorio o en el correo de entrega.

Considerar usuarios de demostración para los perfiles Generador y Administrador, utilizando datos ficticios y un ambiente aislado de pruebas.

No publicar credenciales de cuentas institucionales reales ni claves administrativas de Supabase.

## 6. Tecnologías obligatorias

La arquitectura propuesta debe utilizar:

- C#.
- .NET 10.
- Blazor WebAssembly Standalone.
- PostgreSQL.
- Supabase.
- Supabase Auth.
- Supabase REST API.
- HTML5.
- CSS3.
- Bootstrap 5.
- Git.
- GitHub.
- GitHub Actions.
- GitHub Pages.

El desarrollo se realizará utilizando Visual Studio Code y Codex.

No utilizar ASP.NET Core MVC, SQL Server ni ASP.NET Core Identity.

## 7. Diseño visual y experiencia de usuario

Considerar desde la arquitectura que SICOD tendrá una interfaz institucional, profesional, moderna y adaptable.

La implementación visual deberá utilizar:

- HTML5.
- CSS3.
- Bootstrap 5.
- Hojas de estilo CSS propias.
- Componentes reutilizables.
- Diseño responsive.

No limitar el diseño a los estilos predeterminados de Bootstrap.

Se deberá mantener una identidad visual consistente en todos los módulos.

En esta fase únicamente definir los lineamientos visuales; no desarrollar todavía las pantallas.

## 8. Seguridad y arquitectura

Evaluar los mecanismos de seguridad necesarios para Blazor WebAssembly y Supabase.

Considerar:

- Supabase Auth.
- Row Level Security (RLS).
- Políticas de acceso por perfil.
- Restricciones por área institucional.
- Validación de operaciones críticas mediante funciones PostgreSQL.
- Protección de la generación del consecutivo.
- Protección de la auditoría.
- Manejo seguro de sesiones.
- Protección de credenciales y claves privadas.

No incluir la clave service_role ni credenciales administrativas en el código del cliente.

Identificar los riesgos de seguridad de una aplicación que se ejecuta en el navegador y proponer las medidas correspondientes.

## 9. Documentación solicitada

Analiza los requerimientos y prepara los siguientes documentos:
-REQUISITOS_ASIGNACION.md: documento que conservará los requisitos originales de la asignación académica, incluyendo herramientas de IA, arquitectura de datos, despliegue y criterios de calidad del MVP.
- REQUIREMENTS.md: requerimientos funcionales y no funcionales.
- ARCHITECTURE.md: arquitectura técnica y componentes.
- DATABASE.md: propuesta de modelo relacional con al menos ocho tablas propias.
- BUSINESS_RULES.md: reglas de negocio y consecutivos.
- SECURITY.md: autenticación, autorización y seguridad.
- DEPLOYMENT.md: estrategia de publicación y despliegue.
- README.md: descripción general del proyecto, objetivo y tecnologías.

Los documentos deben ser coherentes entre sí y reflejar los requisitos de la asignación académica.

## 10. Consideraciones generales

- No inventes reglas de negocio que no hayan sido especificadas.
- Identifica las ambigüedades y documenta las decisiones pendientes.
- Distingue entre requisitos obligatorios del MVP y posibles mejoras futuras.
- No amplíes innecesariamente el alcance.
- No propongas funcionalidades que no aporten al objetivo principal.
- Evalúa los riesgos técnicos de la arquitectura seleccionada.
- Considera las limitaciones de los servicios gratuitos.
- No desarrolles todavía código funcional.
- No crees ni modifiques todavía la base de datos.
- No avances a las siguientes fases sin autorización.
- Antes de iniciar cada fase, revisar REQUISITOS_ASIGNACION.md y verificar que las actividades propuestas contribuyan al cumplimiento de la asignación académica.

## 11. Resultado esperado

Al finalizar, presenta:

1. Resumen de los requerimientos.
2. Arquitectura técnica propuesta.
3. Diagrama de componentes.
4. Módulos del sistema.
5. Modelo entidad-relación preliminar con al menos ocho tablas propias propuestas.
6. Descripción de las tablas y sus relaciones.
7. Matriz de perfiles y permisos.
8. Riesgos técnicos y medidas de mitigación.
9. Estrategia de despliegue público.
10. Estrategia para las credenciales de demostración.
11. Decisiones pendientes que requieren confirmación.
12. Alcance funcional propuesto para el MVP.
13. Funcionalidades que se recomienda reservar para futuras versiones.
14. Lista de los documentos creados.

Antes de finalizar, verifica que la arquitectura propuesta contemple todos los requisitos académicos y funcionales.

No continúes con la implementación de otras fases.
