-- Supabase phase 1: profile row is created by Auth signup.
-- Apply with Supabase CLI migrations or the SQL editor in a development project.

create table if not exists public.player_profiles (
    user_id uuid primary key references auth.users (id) on delete cascade,
    display_name text not null,
    display_name_normalized text not null,
    avatar_id integer not null default 0 check (avatar_id >= 0),
    rename_available_at timestamptz,
    created_at timestamptz not null default now(),
    updated_at timestamptz not null default now(),
    constraint player_profiles_display_name_length check (char_length(btrim(display_name)) between 3 and 20),
    constraint player_profiles_display_name_chars check (display_name ~ '^[[:alnum:] _-]+$')
);

create unique index if not exists player_profiles_display_name_unique
    on public.player_profiles (display_name_normalized);

alter table public.player_profiles enable row level security;
revoke all on table public.player_profiles from anon, authenticated;
grant select on table public.player_profiles to authenticated;

drop policy if exists "Players read their own profile" on public.player_profiles;
create policy "Players read their own profile"
    on public.player_profiles for select to authenticated
    using ((select auth.uid()) = user_id);

create or replace function public.create_player_profile()
returns trigger
language plpgsql
security definer
set search_path = ''
as $$
declare
    requested_name text;
    safe_name text;
begin
    requested_name := coalesce(
        nullif(btrim(new.raw_user_meta_data ->> 'display_name'), ''),
        nullif(split_part(coalesce(new.email, ''), '@', 1), ''),
        'Commander'
    );
    safe_name := left(requested_name, 20);
    if char_length(btrim(safe_name)) < 3 or safe_name !~ '^[[:alnum:] _-]+$' then
        safe_name := 'Commander_' || left(replace(new.id::text, '-', ''), 6);
    end if;

    if exists (
        select 1 from public.player_profiles p
        where p.display_name_normalized = lower(safe_name)
    ) then
        safe_name := left(safe_name, 13) || '_' || left(replace(new.id::text, '-', ''), 6);
    end if;

    insert into public.player_profiles (user_id, display_name, display_name_normalized)
    values (new.id, safe_name, lower(safe_name))
    on conflict (user_id) do nothing;
    return new;
end;
$$;

drop trigger if exists on_auth_user_created_player_profile on auth.users;
create trigger on_auth_user_created_player_profile
    after insert on auth.users
    for each row execute procedure public.create_player_profile();

create or replace function public.rename_player(p_display_name text)
returns public.player_profiles
language plpgsql
security definer
set search_path = ''
as $$
declare
    caller_id uuid := auth.uid();
    normalized_name text;
    result public.player_profiles;
begin
    if caller_id is null then
        raise exception 'AUTH_REQUIRED' using errcode = '28000';
    end if;

    normalized_name := lower(btrim(coalesce(p_display_name, '')));
    if char_length(btrim(coalesce(p_display_name, ''))) not between 3 and 20
        or p_display_name !~ '^[[:alnum:] _-]+$' then
        raise exception 'INVALID_DISPLAY_NAME' using errcode = '22023';
    end if;

    update public.player_profiles
    set display_name = btrim(p_display_name),
        display_name_normalized = normalized_name,
        rename_available_at = now() + interval '30 days',
        updated_at = now()
    where user_id = caller_id
      and (rename_available_at is null or rename_available_at <= now())
    returning * into result;

    if not found then
        if exists (select 1 from public.player_profiles where user_id = caller_id) then
            raise exception 'RENAME_COOLDOWN' using errcode = 'P0001';
        end if;
        raise exception 'PROFILE_NOT_FOUND' using errcode = 'P0002';
    end if;
    return result;
exception
    when unique_violation then
        raise exception 'NAME_TAKEN' using errcode = '23505';
end;
$$;

revoke all on function public.create_player_profile() from public, anon, authenticated;
revoke all on function public.rename_player(text) from public, anon;
grant execute on function public.rename_player(text) to authenticated;
