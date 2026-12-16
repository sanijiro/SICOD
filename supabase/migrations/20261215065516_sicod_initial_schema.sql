-- SICOD Fase 4.5 - borrador no ejecutado.
-- No aplicar hasta aprobar las decisiones pendientes documentadas en DATABASE.md.
-- El historial usa date y el ano institucional usa America/Costa_Rica,
-- conforme a las decisiones aprobadas para el MVP.

begin;

create extension if not exists pgcrypto with schema extensions;
create extension if not exists btree_gist with schema extensions;

create table public.areas (
    id uuid primary key default extensions.gen_random_uuid(),
    code text not null unique,
    name text not null unique,
    is_active boolean not null default true,
    created_at timestamptz not null default now()
);

create table public.profiles (
    id uuid primary key default extensions.gen_random_uuid(),
    code text not null unique check (code in ('GENERATOR', 'ADMIN')),
    name text not null unique,
    created_at timestamptz not null default now()
);

create table public.document_statuses (
    id uuid primary key default extensions.gen_random_uuid(),
    code text not null unique,
    name text not null unique,
    created_at timestamptz not null default now()
);

create table public.app_users (
    id uuid primary key default extensions.gen_random_uuid(),
    auth_user_id uuid not null unique references auth.users(id) on delete restrict,
    cedula text not null unique,
    display_name text not null,
    profile_id uuid not null references public.profiles(id) on delete restrict,
    is_active boolean not null default true,
    created_at timestamptz not null default now(),
    updated_at timestamptz not null default now()
);

create table public.annual_counters (
    year smallint primary key,
    last_value bigint not null default 0 check (last_value >= 0)
);

create table public.user_area_assignments (
    id uuid primary key default extensions.gen_random_uuid(),
    user_id uuid not null references public.app_users(id) on delete restrict,
    area_id uuid not null references public.areas(id) on delete restrict,
    valid_from date not null,
    valid_to date,
    created_at timestamptz not null default now(),
    check (valid_to is null or valid_to > valid_from),
    unique (id),
    unique (user_id, valid_from),
    constraint user_area_assignments_no_overlap
        exclude using gist (
            user_id with =,
            daterange(valid_from, coalesce(valid_to, 'infinity'::date), '[)') with &&
        )
);

create unique index user_area_assignments_one_current
    on public.user_area_assignments (user_id)
    where valid_to is null;

create table public.documents (
    id uuid primary key default extensions.gen_random_uuid(),
    number text not null unique,
    sequence_value bigint not null check (sequence_value > 0),
    document_year smallint not null,
    description varchar(500) not null
        check (btrim(description) <> ''),
    area_id uuid not null references public.areas(id) on delete restrict,
    created_by uuid not null references public.app_users(id) on delete restrict,
    status uuid not null references public.document_statuses(id) on delete restrict,
    created_at timestamptz not null default now(),
    unique (document_year, sequence_value),
    check (number = 'DEV-' || sequence_value::text || '-' || document_year::text),
    check (number ~ '^DEV-[1-9][0-9]*-[0-9]{4}$')
);

create table public.document_inactivations (
    id uuid primary key default extensions.gen_random_uuid(),
    document_id uuid not null unique references public.documents(id) on delete restrict,
    inactivated_by uuid not null references public.app_users(id) on delete restrict,
    reason varchar(1000) not null
        check (btrim(reason) <> ''),
    created_at timestamptz not null default now()
);

create table public.audit_events (
    id uuid primary key default extensions.gen_random_uuid(),
    actor_user_id uuid references public.app_users(id) on delete restrict,
    action text not null,
    entity_type text not null,
    entity_id uuid,
    area_id uuid references public.areas(id) on delete restrict,
    metadata jsonb not null default '{}'::jsonb,
    created_at timestamptz not null default now()
);

create index user_area_assignments_user_idx
    on public.user_area_assignments (user_id, valid_from, valid_to);
create index user_area_assignments_area_idx
    on public.user_area_assignments (area_id, valid_from, valid_to);
create index documents_created_by_idx on public.documents (created_by);
create index documents_area_idx on public.documents (area_id);
create index documents_status_idx on public.documents (status);
create index documents_year_idx on public.documents (document_year);
create index documents_created_at_idx on public.documents (created_at);
create index document_inactivations_actor_idx
    on public.document_inactivations (inactivated_by);
create index audit_events_actor_idx on public.audit_events (actor_user_id, created_at);
create index audit_events_entity_idx on public.audit_events (entity_type, entity_id, created_at);
create index audit_events_area_idx on public.audit_events (area_id, created_at);

insert into public.profiles (code, name)
values ('GENERATOR', 'Generador'), ('ADMIN', 'Administrador')
on conflict (code) do nothing;

insert into public.document_statuses (code, name)
values ('ACTIVE', 'Activo'), ('INACTIVE', 'Inactivo')
on conflict (code) do nothing;

commit;
