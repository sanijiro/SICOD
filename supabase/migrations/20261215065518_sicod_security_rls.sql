-- SICOD Fase 4.5 - borrador no ejecutado.

begin;

create schema if not exists private;

revoke all on schema private from public;
revoke all on schema private from anon;
revoke all on schema private from authenticated;
grant usage on schema private to authenticated;

create or replace function private.current_app_user_id()
returns uuid
language sql
stable
security definer
set search_path = pg_catalog, public
as $$
    select au.id
    from public.app_users as au
    where au.auth_user_id = auth.uid()
      and au.is_active;
$$;

create or replace function private.is_active_user()
returns boolean
language sql
stable
security definer
set search_path = pg_catalog, public
as $$
    select private.current_app_user_id() is not null;
$$;

create or replace function private.is_admin()
returns boolean
language sql
stable
security definer
set search_path = pg_catalog, public
as $$
    select exists (
        select 1
        from public.app_users as au
        join public.profiles as p on p.id = au.profile_id
        where au.auth_user_id = auth.uid()
          and au.is_active
          and p.code = 'ADMIN'
    );
$$;

create or replace function private.is_generator()
returns boolean
language sql
stable
security definer
set search_path = pg_catalog, public
as $$
    select exists (
        select 1
        from public.app_users as au
        join public.profiles as p on p.id = au.profile_id
        where au.auth_user_id = auth.uid()
          and au.is_active
          and p.code = 'GENERATOR'
    );
$$;

create or replace function private.is_generator_user(p_user_id uuid)
returns boolean
language sql
stable
security definer
set search_path = pg_catalog, public
as $$
    select exists (
        select 1
        from public.app_users as au
        join public.profiles as p on p.id = au.profile_id
        where au.id = p_user_id
          and p.code = 'GENERATOR'
    );
$$;

create or replace function private.current_area_id()
returns uuid
language sql
stable
security definer
set search_path = pg_catalog, public
as $$
    select uaa.area_id
    from public.user_area_assignments as uaa
    where uaa.user_id = private.current_app_user_id()
      and uaa.valid_from <= current_date
      and (uaa.valid_to is null or current_date < uaa.valid_to)
    limit 1;
$$;

create or replace function private.can_view_document(p_document_id uuid)
returns boolean
language sql
stable
security definer
set search_path = pg_catalog, public
as $$
    select private.is_admin()
        or (
            private.is_generator()
            and exists (
                select 1
                from public.documents as d
                where d.id = p_document_id
                  and (
                      d.created_by = private.current_app_user_id()
                      or d.area_id = private.current_area_id()
                  )
            )
        );
$$;

create or replace function private.prevent_audit_mutation()
returns trigger
language plpgsql
set search_path = pg_catalog, public, private
as $$
begin
    raise exception 'audit_events is immutable';
end;
$$;

revoke all on function private.current_app_user_id() from public, anon, authenticated;
revoke all on function private.is_active_user() from public, anon, authenticated;
revoke all on function private.is_admin() from public, anon, authenticated;
revoke all on function private.is_generator() from public, anon, authenticated;
revoke all on function private.is_generator_user(uuid) from public, anon, authenticated;
revoke all on function private.current_area_id() from public, anon, authenticated;
revoke all on function private.can_view_document(uuid) from public, anon, authenticated;
revoke all on function private.prevent_audit_mutation() from public, anon, authenticated;

grant execute on function private.current_app_user_id() to authenticated;
grant execute on function private.is_active_user() to authenticated;
grant execute on function private.is_admin() to authenticated;
grant execute on function private.is_generator() to authenticated;
grant execute on function private.is_generator_user(uuid) to authenticated;
grant execute on function private.current_area_id() to authenticated;
grant execute on function private.can_view_document(uuid) to authenticated;

create trigger audit_events_immutable
before update or delete on public.audit_events
for each row execute function private.prevent_audit_mutation();

alter table public.areas enable row level security;
alter table public.areas force row level security;
alter table public.profiles enable row level security;
alter table public.profiles force row level security;
alter table public.app_users enable row level security;
alter table public.app_users force row level security;
alter table public.user_area_assignments enable row level security;
alter table public.user_area_assignments force row level security;
alter table public.annual_counters enable row level security;
alter table public.annual_counters force row level security;
alter table public.documents enable row level security;
alter table public.documents force row level security;
alter table public.document_inactivations enable row level security;
alter table public.document_inactivations force row level security;
alter table public.audit_events enable row level security;
alter table public.audit_events force row level security;
alter table public.document_statuses enable row level security;
alter table public.document_statuses force row level security;

create policy areas_select_authenticated
on public.areas for select to authenticated
using (private.is_admin() or (private.is_active_user() and is_active));

create policy profiles_select_authenticated
on public.profiles for select to authenticated
using (private.is_active_user());

create policy app_users_select_self_or_admin
on public.app_users for select to authenticated
using (id = private.current_app_user_id() or private.is_admin());

create policy user_area_assignments_select_self_or_admin
on public.user_area_assignments for select to authenticated
using (
    user_id = private.current_app_user_id()
    or (private.is_admin() and private.is_generator_user(user_id))
);

create policy documents_select_authorized
on public.documents for select to authenticated
using (private.can_view_document(id));

create policy document_inactivations_select_authorized
on public.document_inactivations for select to authenticated
using (private.can_view_document(document_id));

create policy audit_events_select_admin
on public.audit_events for select to authenticated
using (private.is_admin());

create policy document_statuses_select_authenticated
on public.document_statuses for select to authenticated
using (private.is_active_user());

revoke all on table public.areas,
    public.profiles,
    public.app_users,
    public.user_area_assignments,
    public.annual_counters,
    public.documents,
    public.document_inactivations,
    public.audit_events,
    public.document_statuses
from anon;

revoke all on table public.areas,
    public.profiles,
    public.app_users,
    public.user_area_assignments,
    public.annual_counters,
    public.documents,
    public.document_inactivations,
    public.audit_events,
    public.document_statuses
from authenticated;

grant select on public.areas,
    public.profiles,
    public.app_users,
    public.user_area_assignments,
    public.documents,
    public.document_inactivations,
    public.audit_events,
    public.document_statuses
to authenticated;

commit;
