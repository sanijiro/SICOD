-- SICOD - bootstrap manual de la primera cuenta ADMIN y del área ADM.
-- Ejecutar únicamente desde Supabase SQL Editor, después de invitar
-- sania.jimenez@cpic.cr en Authentication > Users.
-- No contiene contraseñas, claves ni service_role.
-- No es una migración y no debe ejecutarse desde Blazor.

begin;

insert into public.areas (code, name, is_active)
values ('ADM', 'Administrativa', true)
on conflict (code) do update
set name = excluded.name,
    is_active = true;

do $$
declare
    v_auth_user_id uuid;
    v_profile_id uuid;
    v_app_user_id uuid;
begin
    select id
      into v_auth_user_id
      from auth.users
     where lower(email) = lower('sania.jimenez@cpic.cr');

    if v_auth_user_id is null then
        raise exception
            'La cuenta Auth sania.jimenez@cpic.cr no existe. Invítela primero desde Supabase Authentication.';
    end if;

    if exists (
        select 1
          from public.app_users
         where auth_user_id = v_auth_user_id
    ) then
        raise exception
            'La cuenta Auth sania.jimenez@cpic.cr ya tiene un registro en app_users; no se modifica.';
    end if;

    select id
      into v_profile_id
      from public.profiles
     where code = 'ADMIN';

    if v_profile_id is null then
        raise exception 'No existe el perfil ADMIN en public.profiles.';
    end if;

    insert into public.app_users (
        auth_user_id,
        cedula,
        display_name,
        profile_id,
        is_active
    )
    values (
        v_auth_user_id,
        '987654321',
        'Valeria Rojas Méndez',
        v_profile_id,
        true
    )
    returning id into v_app_user_id;

    insert into public.audit_events (
        actor_user_id,
        action,
        entity_type,
        entity_id,
        area_id,
        metadata
    )
    values (
        null,
        'USER_BOOTSTRAPPED',
        'app_user',
        v_app_user_id,
        null,
        jsonb_build_object(
            'email', 'sania.jimenez@cpic.cr',
            'profile_code', 'ADMIN',
            'source', 'manual_bootstrap'
        )
    );
end;
$$;

commit;
