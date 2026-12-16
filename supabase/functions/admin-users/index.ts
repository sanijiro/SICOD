import { createClient } from "npm:@supabase/supabase-js@2";

type CreateUserRequest = {
  email?: string;
  cedula?: string;
  display_name?: string;
  profile_code?: "GENERATOR" | "ADMIN";
  area_code?: string;
  redirect_to?: string;
};

const corsHeaders = {
  "Access-Control-Allow-Origin": "*",
  "Access-Control-Allow-Headers": "authorization, x-client-info, apikey, content-type",
  "Access-Control-Allow-Methods": "POST, OPTIONS",
};

const json = (body: unknown, status = 200) =>
  new Response(JSON.stringify(body), {
    status,
    headers: { ...corsHeaders, "Content-Type": "application/json" },
  });

const costaRicaDate = () =>
  new Intl.DateTimeFormat("en-CA", {
    timeZone: "America/Costa_Rica",
    year: "numeric",
    month: "2-digit",
    day: "2-digit",
  }).format(new Date());

Deno.serve(async (request) => {
  if (request.method === "OPTIONS") return new Response("ok", { headers: corsHeaders });
  if (request.method !== "POST") return json({ error: "Método no permitido." }, 405);

  const authorization = request.headers.get("Authorization");
  const accessToken = authorization?.replace(/^Bearer\s+/i, "");
  const supabaseUrl = Deno.env.get("SUPABASE_URL");
  const serviceRoleKey = Deno.env.get("SUPABASE_SERVICE_ROLE_KEY") ??
    Deno.env.get("SERVICE_ROLE_KEY");

  if (!authorization || !accessToken || !supabaseUrl || !serviceRoleKey) {
    return json({ error: "Configuración de autenticación incompleta." }, 500);
  }

  const admin = createClient(supabaseUrl, serviceRoleKey, {
    auth: { autoRefreshToken: false, persistSession: false },
  });

  const { data: authResult, error: authError } = await admin.auth.getUser(accessToken);
  if (authError || !authResult.user) return json({ error: "La sesión no es válida." }, 401);

  const { data: actor, error: actorError } = await admin
    .from("app_users")
    .select("id, is_active, profiles!inner(code)")
    .eq("auth_user_id", authResult.user.id)
    .maybeSingle();

  const actorProfiles = actor?.profiles as { code?: string } | { code?: string }[] | null;
  const actorProfileCode = Array.isArray(actorProfiles)
    ? actorProfiles[0]?.code
    : actorProfiles?.code;
  if (actorError || !actor || !actor.is_active || actorProfileCode?.toUpperCase() !== "ADMIN") {
    return json({ error: "Solo un Administrador activo puede realizar esta operación." }, 403);
  }

  let body: CreateUserRequest;
  try {
    body = await request.json();
  } catch {
    return json({ error: "El cuerpo de la solicitud no es JSON válido." }, 400);
  }

  const email = body.email?.trim().toLowerCase();
  const cedula = body.cedula?.trim();
  const displayName = body.display_name?.trim();
  const profileCode = body.profile_code;
  const areaCode = body.area_code?.trim();
  const redirectTo = body.redirect_to?.trim();

  if (!email || !email.includes("@") || !cedula || !displayName || !profileCode) {
    return json({ error: "Email, cédula, nombre completo y perfil son obligatorios." }, 400);
  }

  if (!redirectTo || !isAllowedInviteRedirect(redirectTo)) {
    return json({ error: "El retorno de la invitaciÃ³n no estÃ¡ configurado para este entorno." }, 400);
  }

  // No se permite crear ni administrar cuentas ADMIN desde este endpoint.
  // El bootstrap del primer Administrador debe hacerse mediante un procedimiento separado y autorizado.
  if (profileCode !== "GENERATOR") {
    return json({ error: "Este endpoint solo permite crear cuentas GENERATOR." }, 403);
  }

  if (!areaCode) return json({ error: "El área es obligatoria para un GENERATOR." }, 400);

  const { data: profile, error: profileError } = await admin
    .from("profiles")
    .select("id, code")
    .eq("code", profileCode)
    .single();
  if (profileError || !profile) return json({ error: "El perfil solicitado no existe." }, 400);

  const { data: area, error: areaError } = await admin
    .from("areas")
    .select("id, code, is_active")
    .eq("code", areaCode)
    .single();
  if (areaError || !area || !area.is_active) {
    return json({ error: "El área solicitada no existe o está inactiva." }, 400);
  }

  const { data: invited, error: inviteError } = await admin.auth.admin.inviteUserByEmail(email, {
    redirectTo,
  });
  if (inviteError || !invited.user) {
    return json({ error: inviteError?.message ?? "No fue posible enviar la invitación." }, 409);
  }

  const authUserId = invited.user.id;
  const { data: appUser, error: appUserError } = await admin
    .from("app_users")
    .insert({
      auth_user_id: authUserId,
      cedula,
      display_name: displayName,
      profile_id: profile.id,
      is_active: true,
    })
    .select("id, auth_user_id, cedula, display_name, profile_id, is_active")
    .single();

  if (appUserError || !appUser) {
    await admin.auth.admin.deleteUser(authUserId);
    return json({ error: "No fue posible registrar el usuario institucional." }, 409);
  }

  const { error: assignmentError } = await admin.from("user_area_assignments").insert({
    user_id: appUser.id,
    area_id: area.id,
    valid_from: costaRicaDate(),
  });

  if (assignmentError) {
    await admin.from("app_users").delete().eq("id", appUser.id);
    await admin.auth.admin.deleteUser(authUserId);
    return json({ error: "No fue posible asignar el área institucional." }, 409);
  }

  const { error: auditError } = await admin.from("audit_events").insert({
    actor_user_id: actor.id,
    action: "USER_CREATED",
    entity_type: "app_user",
    entity_id: appUser.id,
    area_id: area.id,
    metadata: { profile_code: profileCode, email },
  });

  if (auditError) {
    await admin.from("user_area_assignments").delete().eq("user_id", appUser.id);
    await admin.from("app_users").delete().eq("id", appUser.id);
    await admin.auth.admin.deleteUser(authUserId);
    return json({ error: "No fue posible registrar la auditoría de la operación." }, 500);
  }

  return json({
    message: "Invitación enviada y usuario institucional creado.",
    user: {
      id: appUser.id,
      auth_user_id: appUser.auth_user_id,
      email,
      profile_code: profileCode,
      area_code: area.code,
    },
  }, 201);
});

function isAllowedInviteRedirect(value: string): boolean {
  const configured = (Deno.env.get("SICOD_ALLOWED_INVITE_REDIRECTS") ?? "")
    .split(",")
    .map((item) => item.trim())
    .filter(Boolean);
  const allowed = [
    "http://localhost:5070/auth/callback",
    "http://127.0.0.1:5070/auth/callback",
    ...configured,
  ];
  return allowed.includes(value);
}
