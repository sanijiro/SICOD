# Publicación y despliegue

## Flujo

1. Código en GitHub con ramas y commits trazables.
2. GitHub Actions restaura, compila y publica Blazor WASM .NET 10.
3. El artefacto se despliega en GitHub Pages mediante el flujo oficial de Pages.
4. El frontend usa la URL del proyecto y variables públicas de Supabase (`Project URL`, `anon key`); ningún secreto de servidor se compila en el cliente.

## Compatibilidad con GitHub Pages

GitHub Pages sirve contenido estático, por lo que es adecuado para Blazor WASM Standalone. Deben resolverse el `base href` si el sitio vive bajo `/repositorio/`, los archivos `.wasm`/DLL con MIME correcto, compresión y fallback de rutas SPA. La recarga directa de una ruta puede producir 404; se mitigará con `404.html` compatible con Blazor o navegación basada en rutas que el hosting soporte.

Supabase Auth y REST API funcionan desde el navegador mediante HTTPS y CORS configurado para la URL de Pages. Se verificará redirección de autenticación, expiración de tokens y comportamiento sin conexión. GitHub Pages no ejecuta código servidor, no guarda secretos y no sustituye RLS.

La Edge Function `admin-users` se desplegará por separado en Supabase cuando sea aprobada. Su secreto administrativo deberá configurarse únicamente como secreto del entorno de Supabase. La función validará el JWT del Administrador y solo podrá crear o administrar cuentas Generador; nunca se enviará `service_role` al cliente ni se incluirá en artefactos de GitHub Pages.

## Limitaciones y alternativas

Los límites de GitHub Pages y del plan gratuito de Supabase pueden afectar cuotas, pausas, almacenamiento y rendimiento. El MVP usará consultas paginadas y datos de demo. Si se necesita backend, secretos o tareas servidor, alternativas gratuitas a evaluar son Cloudflare Pages/Workers, Vercel o Netlify; la decisión debe conservar Blazor WASM y Supabase si siguen siendo requisitos.

El método exacto de autorización, despliegue y rotación de secretos de la Edge Function queda pendiente de aprobación.

## Demostración

Se documentarán en el repositorio o entrega dos cuentas ficticias: una Generador y una Administrador, con datos aislados. Las contraseñas no se reutilizarán en cuentas reales. La URL pública permitirá cargar la aplicación y la pantalla de inicio, mientras las operaciones exigirán autenticación.

