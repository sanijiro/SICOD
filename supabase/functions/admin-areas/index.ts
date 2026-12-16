import { createClient } from "npm:@supabase/supabase-js@2";

const allowedOrigins = ["http://localhost:5070", "http://127.0.0.1:5070", ...(Deno.env.get("SICOD_ALLOWED_ORIGINS") ?? "")
  .split(",")
  .map((origin) => origin.trim())
  .filter(Boolean)];

const corsHeaders = (request: Request) => ({
  "Access-Control-Allow-Origin": allowedOrigins.includes(request.headers.get("Origin") ?? "")
    ? request.headers.get("Origin")!
    : "null",
  "Access-Control-Allow-Headers": "authorization, x-client-info, apikey, content-type",
  "Access-Control-Allow-Methods": "GET, POST, OPTIONS",
  "Access-Control-Allow-Private-Network": "true",
  "Access-Control-Max-Age": "600",
  "Vary": "Origin, Access-Control-Request-Headers",
  "Access-Control-Allow-Credentials": "true",
});

const json = (request: Request, body: unknown, status = 200) => new Response(JSON.stringify(body), {
  status,
  headers: { ...corsHeaders(request), "Content-Type": "application/json" },
});

Deno.serve(async (request) => {
  if (request.method === "OPTIONS") return new Response("ok", { headers: corsHeaders(request) });
  if (request.method !== "POST" && request.method !== "GET") return json(request, { error: "Método no permitido." }, 405);

  const authorization = request.headers.get("Authorization");
  const accessToken = authorization?.replace(/^Bearer\s+/i, "");
  const supabaseUrl = Deno.env.get("SUPABASE_URL");
  const serviceRoleKey = Deno.env.get("SUPABASE_SERVICE_ROLE_KEY") ??
    Deno.env.get("SERVICE_ROLE_KEY");
  if (!accessToken || !supabaseUrl || !serviceRoleKey) {
    return json(request, { error: "Configuración de autenticación incompleta." }, 500);
  }

  const admin = createClient(supabaseUrl, serviceRoleKey, { auth: { persistSession: false } });
  const { data: authResult, error: authError } = await admin.auth.getUser(accessToken);
  if (authError || !authResult.user) return json(request, { error: "La sesión no es válida." }, 401);

  const { data: actor, error: actorError } = await admin
    .from("app_users")
    .select("id, profile_id, is_active")
    .eq("auth_user_id", authResult.user.id)
    .limit(1)
    .maybeSingle();
  if (actorError) {
    return json(request, { error: `ADMIN_QUERY_FAILED: ${actorError.code ?? "unknown"}` }, 403);
  }
  if (!actor) {
    return json(request, { error: "ADMIN_RECORD_NOT_FOUND: no existe un usuario institucional para esta sesión." }, 403);
  }
  if (!actor.is_active) {
    return json(request, { error: "ADMIN_INACTIVE: el usuario institucional está inactivo." }, 403);
  }
  const { data: actorProfile, error: actorProfileError } = await admin
    .from("profiles")
    .select("code")
    .eq("id", actor.profile_id)
    .maybeSingle();
  if (actorProfileError) {
    return json(request, { error: `ADMIN_PROFILE_QUERY_FAILED: ${actorProfileError.code ?? "unknown"}` }, 403);
  }
  if (actorProfile?.code?.toUpperCase() !== "ADMIN") {
    return json(request, { error: "ADMIN_PROFILE_INVALID: el usuario no tiene perfil ADMIN." }, 403);
  }

  if (request.method === "GET") {
    const { data: areas, error: areasError } = await admin
      .from("areas")
      .select("id, code, name, is_active")
      .eq("is_active", true)
      .order("code", { ascending: true });
    if (areasError) return json(request, { error: "No fue posible consultar las áreas activas." }, 500);
    return new Response(JSON.stringify({ areas: areas ?? [] }), {
      status: 200,
      headers: { ...corsHeaders(request), "Content-Type": "application/json" },
    });
  }

  let body: { action?: string; code?: string; name?: string };
  try { body = await request.json(); } catch { return json(request, { error: "El cuerpo no es JSON válido." }, 400); }
  if (body.action === "list") {
    const { data: areas, error: areasError } = await admin
      .from("areas")
      .select("id, code, name, is_active")
      .eq("is_active", true)
      .order("code", { ascending: true });
    if (areasError) return json(request, { error: "No fue posible consultar las áreas activas." }, 500);
    return json(request, { areas: areas ?? [] });
  }

  const code = body.code?.trim().toUpperCase();
  const name = body.name?.trim();
  if (!code || !/^[A-Z0-9_]{2,20}$/.test(code) || !name || name.length > 120) {
    return json(request, { error: "Código o nombre de área inválido." }, 400);
  }

  const { data: area, error: areaError } = await admin
    .from("areas")
    .insert({ code, name, is_active: true })
    .select("id, code, name, is_active")
    .single();
  if (areaError || !area) {
    return json(request, { error: areaError?.code === "23505" ? "El código del área ya existe." : "No fue posible crear el área." }, 409);
  }

  const { error: auditError } = await admin.from("audit_events").insert({
    actor_user_id: actor.id,
    action: "AREA_CREATED",
    entity_type: "area",
    entity_id: area.id,
    area_id: area.id,
    metadata: { code: area.code, name: area.name },
  });
  if (auditError) return json(request, { error: "El área fue creada, pero no se pudo registrar la auditoría." }, 500);

  return json(request, { message: "Área creada correctamente.", area }, 201);
});
