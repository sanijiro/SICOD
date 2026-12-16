-- SICOD Fase 4.5 - borrador no ejecutado.
-- La zona horaria institucional aprobada es America/Costa_Rica.

begin;

create or replace function public.generate_document(p_description text)
returns table (
    id uuid,
    number text,
    description text,
    sequence_value bigint,
    document_year smallint,
    area_id uuid,
    created_by uuid,
    status uuid,
    created_at timestamptz
)
language plpgsql
security definer
set search_path = pg_catalog, public, private
as $$
declare
    v_user_id uuid;
    v_area_id uuid;
    v_status_id uuid;
    v_year smallint;
    v_sequence bigint;
    v_document_id uuid;
begin
    if auth.uid() is null then
        raise exception 'authentication required';
    end if;

    if not private.is_generator() then
        raise exception 'only active generators may create documents';
    end if;

    if p_description is null
       or btrim(p_description) = ''
       or char_length(p_description) > 500 then
        raise exception 'description is required and cannot exceed 500 characters';
    end if;

    v_user_id := private.current_app_user_id();
    v_area_id := private.current_area_id();
    if v_area_id is null then
        raise exception 'an active area assignment is required';
    end if;

    -- The institutional year is calculated with the approved timezone.
    v_year := extract(year from timezone('America/Costa_Rica', clock_timestamp()))::smallint;

    select ds.id into strict v_status_id
    from public.document_statuses as ds
    where ds.code = 'ACTIVE';

    insert into public.annual_counters (year, last_value)
    values (v_year, 1)
    on conflict (year) do update
        set last_value = public.annual_counters.last_value + 1
    returning last_value into v_sequence;

    insert into public.documents (
        number,
        sequence_value,
        document_year,
        description,
        area_id,
        created_by,
        status
    )
    values (
        'DEV-' || v_sequence::text || '-' || v_year::text,
        v_sequence,
        v_year,
        p_description,
        v_area_id,
        v_user_id,
        v_status_id
    )
    returning public.documents.id into v_document_id;

    insert into public.audit_events (
        actor_user_id, action, entity_type, entity_id, area_id, metadata
    )
    values (
        v_user_id,
        'DOCUMENT_GENERATED',
        'DOCUMENT',
        v_document_id,
        v_area_id,
        jsonb_build_object('number', 'DEV-' || v_sequence::text || '-' || v_year::text)
    );

    return query
    select d.id, d.number, d.description::text, d.sequence_value, d.document_year,
           d.area_id, d.created_by, d.status, d.created_at
    from public.documents as d
    where d.id = v_document_id;
end;
$$;

create or replace function public.inactivate_document(
    p_document_id uuid,
    p_reason text
)
returns void
language plpgsql
security definer
set search_path = pg_catalog, public, private
as $$
declare
    v_user_id uuid;
    v_is_admin boolean;
    v_created_by uuid;
    v_area_id uuid;
    v_number text;
    v_description text;
    v_active_status uuid;
    v_inactive_status uuid;
begin
    if auth.uid() is null then
        raise exception 'authentication required';
    end if;

    v_user_id := private.current_app_user_id();
    if v_user_id is null then
        raise exception 'active SICOD user required';
    end if;

    if p_reason is null
       or btrim(p_reason) = ''
       or char_length(p_reason) > 1000 then
        raise exception 'inactivation reason is required and cannot exceed 1000 characters';
    end if;

    v_is_admin := private.is_admin();

    select d.created_by, d.area_id, d.number, d.description
    into strict v_created_by, v_area_id, v_number, v_description
    from public.documents as d
    join public.document_statuses as ds on ds.id = d.status
    where d.id = p_document_id
      and ds.code = 'ACTIVE'
    for update;

    if not v_is_admin and v_created_by <> v_user_id then
        raise exception 'generator may inactivate only own documents';
    end if;

    select id into strict v_active_status
    from public.document_statuses where code = 'ACTIVE';
    select id into strict v_inactive_status
    from public.document_statuses where code = 'INACTIVE';

    insert into public.document_inactivations (document_id, inactivated_by, reason)
    values (p_document_id, v_user_id, p_reason);

    update public.documents
    set status = v_inactive_status
    where id = p_document_id and status = v_active_status;

    insert into public.audit_events (
        actor_user_id, action, entity_type, entity_id, area_id, metadata
    )
    values (
        v_user_id,
        'DOCUMENT_INACTIVATED',
        'DOCUMENT',
        p_document_id,
        v_area_id,
        jsonb_build_object('number', v_number, 'description', v_description)
    );
end;
$$;

revoke all on function public.generate_document(text) from public;
revoke all on function public.generate_document(text) from anon;
revoke all on function public.generate_document(text) from authenticated;
grant execute on function public.generate_document(text) to authenticated;

revoke all on function public.inactivate_document(uuid, text) from public;
revoke all on function public.inactivate_document(uuid, text) from anon;
revoke all on function public.inactivate_document(uuid, text) from authenticated;
grant execute on function public.inactivate_document(uuid, text) to authenticated;

commit;
