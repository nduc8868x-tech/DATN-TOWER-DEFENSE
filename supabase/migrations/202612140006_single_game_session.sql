begin;

create schema if not exists private_game;

create table private_game.login_leases (
    user_id uuid primary key references auth.users(id) on delete cascade,
    session_id uuid not null references auth.sessions(id) on delete cascade,
    expires_at timestamptz not null
);
create index login_leases_session on private_game.login_leases (session_id);

alter table private_game.login_leases enable row level security;
revoke all on private_game.login_leases from public, anon, authenticated;

create function public.claim_game_session()
returns integer
language plpgsql
security definer
set search_path = ''
as $$
declare
    player uuid := auth.uid();
    session uuid := nullif(auth.jwt()->>'session_id', '')::uuid;
    granted boolean;
begin
    if player is null or session is null or not exists (
        select 1 from auth.sessions where id = session and user_id = player
    ) then
        return 0;
    end if;

    insert into private_game.login_leases as lease (user_id, session_id, expires_at)
    values (player, session, clock_timestamp() + interval '90 seconds')
    on conflict (user_id) do update
        set session_id = excluded.session_id,
            expires_at = clock_timestamp() + interval '90 seconds'
        where lease.session_id = excluded.session_id or lease.expires_at <= clock_timestamp()
    returning true into granted;

    return case when granted then 90 else 0 end;
end;
$$;

create function public.renew_game_session()
returns integer
language sql
security definer
set search_path = ''
as $$
    with renewed as (
        update private_game.login_leases
        set expires_at = clock_timestamp() + interval '90 seconds'
        where user_id = auth.uid()
          and session_id = nullif(auth.jwt()->>'session_id', '')::uuid
          and expires_at > clock_timestamp()
        returning 90 as seconds
    )
    select coalesce((select seconds from renewed), 0);
$$;

create function public.release_game_session()
returns void
language sql
security definer
set search_path = ''
as $$
    delete from private_game.login_leases
    where user_id = auth.uid()
      and session_id = nullif(auth.jwt()->>'session_id', '')::uuid;
$$;

create function public.game_session_user()
returns uuid
language sql
stable
security definer
set search_path = ''
as $$
    select user_id
    from private_game.login_leases
    where user_id = auth.uid()
      and session_id = nullif(auth.jwt()->>'session_id', '')::uuid
      and expires_at > statement_timestamp();
$$;

create function public.enforce_game_session()
returns void
language plpgsql
set search_path = ''
as $$
begin
    if auth.role() is distinct from 'authenticated' then
        return;
    end if;

    if current_setting('request.method', true) = 'POST'
       and current_setting('request.path', true) in (
           '/rpc/claim_game_session', '/rpc/renew_game_session', '/rpc/release_game_session'
       ) then
        return;
    end if;

    if public.game_session_user() is null then
        raise exception using errcode = 'PT403', message = 'game_session_inactive';
    end if;
end;
$$;

revoke execute on function public.claim_game_session(), public.renew_game_session(),
    public.release_game_session(), public.game_session_user(), public.enforce_game_session() from public, anon;
grant execute on function public.claim_game_session(), public.renew_game_session(),
    public.release_game_session(), public.game_session_user() to authenticated;
-- PostgREST invokes the hook for every role, including public reads and payment callbacks.
grant execute on function public.enforce_game_session() to authenticated, anon, service_role;

do $$
begin
    if exists (
        select 1 from pg_db_role_setting settings
        cross join lateral unnest(settings.setconfig) entry
        where settings.setrole = ('authenticator'::regrole)::oid
          and settings.setdatabase in (0, (select oid from pg_database where datname = current_database()))
          and entry like 'pgrst.db_pre_request=%'
          and entry <> 'pgrst.db_pre_request=public.enforce_game_session'
    ) then
        raise exception 'Existing PostgREST pre-request hook must call public.enforce_game_session()';
    end if;
end;
$$;

alter role authenticator set pgrst.db_pre_request = 'public.enforce_game_session';
notify pgrst, 'reload config';
notify pgrst, 'reload schema';

commit;
