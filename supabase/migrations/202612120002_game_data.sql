-- DATN Tower Defense: persistent game data for Supabase.
-- Client-facing economic/social writes use narrowly-scoped RPCs; ranked settlement
-- is restricted to service_role until the result-verification function is deployed.

create extension if not exists pgcrypto;

-- Public catalog; prices are authoritative here, never accepted from Unity.
create table if not exists public.shop_catalog (
    item_id text primary key,
    title text not null,
    kind text not null check (kind in ('enemy_skin','tower_skin','consumable')),
    rarity text not null default 'COMMON',
    equipment_slot text,
    currency_id text not null check (currency_id in ('crystals','gems')),
    price integer not null check (price >= 0),
    active boolean not null default true,
    catalog_version integer not null default 1,
    updated_at timestamptz not null default now()
);
alter table public.shop_catalog enable row level security;
revoke all on public.shop_catalog from anon, authenticated;
grant select on public.shop_catalog to anon, authenticated;
drop policy if exists "Active catalog is readable" on public.shop_catalog;
create policy "Active catalog is readable" on public.shop_catalog
    for select to anon, authenticated using (active);

insert into public.shop_catalog(item_id,title,kind,rarity,equipment_slot,currency_id,price) values
('enemy-skin-01','QUÁI RỪNG','enemy_skin','COMMON','enemy-appearance-default','crystals',250),
('enemy-skin-02','QUÁI ĐỒNG','enemy_skin','RARE','enemy-appearance-default','crystals',500),
('enemy-skin-03','QUÁI LỬA','enemy_skin','RARE','enemy-appearance-default','crystals',700),
('enemy-skin-04','QUÁI BĂNG','enemy_skin','RARE','enemy-appearance-default','crystals',700),
('enemy-skin-05','QUÁI SÉT','enemy_skin','EPIC','enemy-appearance-default','gems',1500),
('enemy-skin-06','QUÁI ĐỘC','enemy_skin','RARE','enemy-appearance-default','crystals',900),
('forest','FOREST ARCHER','tower_skin','RARE','skin-arrow','gems',350),
('fire','INFERNO ARCHER','tower_skin','EPIC','skin-arrow','gems',700),
('ice','FROST TOWER','tower_skin','RARE','skin-frost','gems',850),
('ancient','LIGHTNING TOWER','tower_skin','EPIC','skin-lightning','gems',1200),
('venom','POISON TOWER','tower_skin','RARE','skin-poison','gems',900),
('steel','BRONZE CANNON','tower_skin','RARE','skin-cannon','gems',500),
('energy','ENERGY PACK','consumable','RARE',null,'crystals',100),
('crystal','CRYSTAL PACK','consumable','COMMON',null,'crystals',200),
('starter','STARTER PACK','consumable','EPIC',null,'gems',350),
('heal','HEAL TOKEN','consumable','COMMON',null,'crystals',150),
('star','STAR TOKEN','consumable','RARE',null,'crystals',300),
('boost','SPEED BOOST','consumable','COMMON',null,'crystals',250)
on conflict (item_id) do update set title=excluded.title,kind=excluded.kind,rarity=excluded.rarity,
    equipment_slot=excluded.equipment_slot,currency_id=excluded.currency_id,price=excluded.price,
    active=true,catalog_version=public.shop_catalog.catalog_version+1,updated_at=now();

create table if not exists public.wallets (
    user_id uuid not null references auth.users(id) on delete cascade,
    currency_id text not null check (currency_id in ('crystals','gems')),
    balance bigint not null default 0 check (balance >= 0),
    updated_at timestamptz not null default now(),
    primary key(user_id,currency_id)
);
create table if not exists public.wallet_ledger (
    transaction_id uuid primary key default gen_random_uuid(),
    user_id uuid not null references auth.users(id) on delete cascade,
    currency_id text not null check (currency_id in ('crystals','gems')),
    delta bigint not null,
    reason text not null,
    reference_id text,
    idempotency_key uuid not null,
    created_at timestamptz not null default now(),
    unique(user_id,idempotency_key)
);
create index if not exists wallet_ledger_user_time on public.wallet_ledger(user_id,created_at desc);
create table if not exists public.player_inventory (
    user_id uuid not null references auth.users(id) on delete cascade,
    item_id text not null references public.shop_catalog(item_id),
    quantity integer not null default 0 check (quantity >= 0),
    acquired_at timestamptz not null default now(),
    updated_at timestamptz not null default now(),
    primary key(user_id,item_id)
);
create table if not exists public.player_equipment (
    user_id uuid not null references auth.users(id) on delete cascade,
    equipment_slot text not null,
    item_id text not null references public.shop_catalog(item_id),
    updated_at timestamptz not null default now(),
    primary key(user_id,equipment_slot)
);
create table if not exists public.shop_action_requests (
    user_id uuid not null references auth.users(id) on delete cascade,
    request_id uuid not null,
    action text not null check(action in ('purchase','consume')),
    item_id text not null references public.shop_catalog(item_id),
    result_quantity integer,
    created_at timestamptz not null default now(),
    primary key(user_id,request_id)
);
alter table public.wallets enable row level security;
alter table public.wallet_ledger enable row level security;
alter table public.player_inventory enable row level security;
alter table public.player_equipment enable row level security;
revoke all on public.wallets,public.wallet_ledger,public.player_inventory,public.player_equipment,public.shop_action_requests from anon,authenticated;
grant select on public.wallets,public.wallet_ledger,public.player_inventory,public.player_equipment to authenticated;
create policy "Read own wallets" on public.wallets for select to authenticated using ((select auth.uid())=user_id);
create policy "Read own ledger" on public.wallet_ledger for select to authenticated using ((select auth.uid())=user_id);
create policy "Read own inventory" on public.player_inventory for select to authenticated using ((select auth.uid())=user_id);
create policy "Read own equipment" on public.player_equipment for select to authenticated using ((select auth.uid())=user_id);

create or replace function public.initialize_player_data()
returns trigger language plpgsql security definer set search_path = '' as $$
begin
    insert into public.wallets(user_id,currency_id,balance) values
        (new.id,'crystals',1250),(new.id,'gems',480) on conflict do nothing;
    insert into public.wallet_ledger(user_id,currency_id,delta,reason,idempotency_key)
    values (new.id,'crystals',1250,'starter_grant',gen_random_uuid()),
           (new.id,'gems',480,'starter_grant',gen_random_uuid())
    on conflict (user_id,idempotency_key) do nothing;
    return new;
end $$;
drop trigger if exists on_auth_user_created_game_data on auth.users;
create trigger on_auth_user_created_game_data after insert on auth.users
for each row execute procedure public.initialize_player_data();

-- Backfill accounts created after the profile/auth migration was applied but before this migration.
insert into public.wallets(user_id,currency_id,balance)
select u.id,c.currency_id,c.balance
from auth.users u cross join (values ('crystals',1250),('gems',480)) as c(currency_id,balance)
on conflict(user_id,currency_id) do nothing;
insert into public.wallet_ledger(user_id,currency_id,delta,reason,idempotency_key)
select u.id,c.currency_id,c.balance,'starter_grant',gen_random_uuid()
from auth.users u cross join (values ('crystals',1250),('gems',480)) as c(currency_id,balance)
where not exists(select 1 from public.wallet_ledger l where l.user_id=u.id and l.currency_id=c.currency_id and l.reason='starter_grant')
on conflict(user_id,idempotency_key) do nothing;

create or replace function public.shop_purchase(p_item_id text,p_request_id uuid)
returns jsonb language plpgsql security definer set search_path = '' as $$
declare
    caller uuid := auth.uid();
    item public.shop_catalog;
    prior public.wallet_ledger;
    updated_balance bigint;
    current_balance bigint;
begin
    if caller is null then raise exception 'AUTH_REQUIRED' using errcode='28000'; end if;
    if p_request_id is null then raise exception 'REQUEST_ID_REQUIRED' using errcode='22023'; end if;
    select * into prior from public.wallet_ledger where user_id=caller and idempotency_key=p_request_id;
    if found then
      if prior.reference_id is distinct from p_item_id then raise exception 'IDEMPOTENCY_KEY_REUSED' using errcode='22023'; end if;
      return jsonb_build_object('ok',true,'duplicate',true,'transaction_id',prior.transaction_id);
    end if;
    select * into item from public.shop_catalog where item_id=p_item_id and active for share;
    if not found then raise exception 'ITEM_NOT_AVAILABLE' using errcode='P0002'; end if;
    -- Serialize purchases for the same wallet. Recheck the idempotency key after
    -- obtaining the lock so concurrent retries cannot charge twice.
    select balance into current_balance from public.wallets
      where user_id=caller and currency_id=item.currency_id for update;
    if not found then raise exception 'INSUFFICIENT_FUNDS' using errcode='P0001'; end if;
    select * into prior from public.wallet_ledger where user_id=caller and idempotency_key=p_request_id;
    if found then
      if prior.reference_id is distinct from p_item_id then raise exception 'IDEMPOTENCY_KEY_REUSED' using errcode='22023'; end if;
      return jsonb_build_object('ok',true,'duplicate',true,'transaction_id',prior.transaction_id);
    end if;
    if item.equipment_slot is not null and exists(select 1 from public.player_inventory where user_id=caller and item_id=p_item_id and quantity>0) then
        raise exception 'ITEM_ALREADY_OWNED' using errcode='P0001';
    end if;
    update public.wallets set balance=balance-item.price,updated_at=now()
      where user_id=caller and currency_id=item.currency_id and balance>=item.price returning balance into updated_balance;
    if not found then raise exception 'INSUFFICIENT_FUNDS' using errcode='P0001'; end if;
    insert into public.wallet_ledger(user_id,currency_id,delta,reason,reference_id,idempotency_key)
      values(caller,item.currency_id,-item.price,'shop_purchase',p_item_id,p_request_id);
    insert into public.player_inventory(user_id,item_id,quantity)
      values(caller,p_item_id,1)
      on conflict(user_id,item_id) do update set quantity=public.player_inventory.quantity+1,updated_at=now();
    return jsonb_build_object('ok',true,'balance',updated_balance,'currency',item.currency_id,'item_id',p_item_id);
end $$;

create or replace function public.shop_equip(p_item_id text)
returns void language plpgsql security definer set search_path = '' as $$
declare caller uuid:=auth.uid(); item public.shop_catalog;
begin
    if caller is null then raise exception 'AUTH_REQUIRED' using errcode='28000'; end if;
    select * into item from public.shop_catalog where item_id=p_item_id and active;
    if not found or item.equipment_slot is null then raise exception 'ITEM_NOT_EQUIPPABLE' using errcode='22023'; end if;
    if not exists(select 1 from public.player_inventory where user_id=caller and item_id=p_item_id and quantity>0) then
        raise exception 'ITEM_NOT_OWNED' using errcode='P0001'; end if;
    insert into public.player_equipment(user_id,equipment_slot,item_id) values(caller,item.equipment_slot,p_item_id)
    on conflict(user_id,equipment_slot) do update set item_id=excluded.item_id,updated_at=now();
end $$;

create or replace function public.shop_consume(p_item_id text,p_request_id uuid)
returns integer language plpgsql security definer set search_path = '' as $$
declare
    caller uuid:=auth.uid();
    item public.shop_catalog;
    remaining integer;
    request public.shop_action_requests;
begin
    if caller is null then raise exception 'AUTH_REQUIRED' using errcode='28000'; end if;
    if p_request_id is null then raise exception 'REQUEST_ID_REQUIRED' using errcode='22023'; end if;
    select * into item from public.shop_catalog where item_id=p_item_id and kind='consumable' and active;
    if not found then raise exception 'ITEM_NOT_CONSUMABLE' using errcode='22023'; end if;
    insert into public.shop_action_requests(user_id,request_id,action,item_id) values(caller,p_request_id,'consume',p_item_id)
      on conflict(user_id,request_id) do nothing;
    if not found then
      select * into request from public.shop_action_requests where user_id=caller and request_id=p_request_id;
      if request.item_id<>p_item_id or request.action<>'consume' then raise exception 'IDEMPOTENCY_KEY_REUSED' using errcode='22023'; end if;
      return coalesce(request.result_quantity,0);
    end if;
    update public.player_inventory set quantity=quantity-1,updated_at=now()
    where user_id=caller and item_id=p_item_id and quantity>0 returning quantity into remaining;
    if not found then raise exception 'ITEM_NOT_OWNED' using errcode='P0001'; end if;
    update public.shop_action_requests set result_quantity=remaining where user_id=caller and request_id=p_request_id;
    return remaining;
end $$;

-- Campaign cloud save is a convenience sync; PvE results remain client-reported and are not anti-cheat proof.
create table if not exists public.campaign_progress (
    user_id uuid not null references auth.users(id) on delete cascade,
    level_id text not null check (level_id ~ '^Level(0[1-9]|1[0-4])$'),
    difficulty smallint not null check (difficulty between 0 and 2),
    best_stars smallint not null default 0 check (best_stars between 0 and 3),
    best_lives integer not null default 0 check (best_lives>=0),
    updated_at timestamptz not null default now(),
    primary key(user_id,level_id,difficulty)
);
create table if not exists public.campaign_runs (
    run_id uuid primary key default gen_random_uuid(),
    user_id uuid not null references auth.users(id) on delete cascade,
    client_run_id uuid not null,
    level_id text not null,
    difficulty smallint not null check(difficulty between 0 and 2),
    outcome text not null check(outcome in ('win','loss')),
    stars smallint not null check(stars between 0 and 3),
    lives_remaining integer not null check(lives_remaining>=0),
    ended_at timestamptz not null,
    unique(user_id,client_run_id)
);
create index if not exists campaign_runs_recent on public.campaign_runs(user_id,ended_at desc);
alter table public.campaign_progress enable row level security;
alter table public.campaign_runs enable row level security;
revoke all on public.campaign_progress,public.campaign_runs from anon,authenticated;
grant select on public.campaign_progress,public.campaign_runs to authenticated;
create policy "Read own campaign progress" on public.campaign_progress for select to authenticated using((select auth.uid())=user_id);
create policy "Read own campaign history" on public.campaign_runs for select to authenticated using((select auth.uid())=user_id);
create or replace function public.save_campaign_run(p_client_run_id uuid,p_level_id text,p_difficulty smallint,p_outcome text,p_stars smallint,p_lives integer,p_ended_at timestamptz)
returns void language plpgsql security definer set search_path = '' as $$
declare caller uuid:=auth.uid();
begin
    if caller is null then raise exception 'AUTH_REQUIRED' using errcode='28000'; end if;
    if p_level_id !~ '^Level(0[1-9]|1[0-4])$' or p_difficulty not between 0 and 2 or p_outcome not in ('win','loss') or p_stars not between 0 and 3 or p_lives<0 then
      raise exception 'INVALID_CAMPAIGN_RUN' using errcode='22023'; end if;
    insert into public.campaign_runs(user_id,client_run_id,level_id,difficulty,outcome,stars,lives_remaining,ended_at)
      values(caller,p_client_run_id,p_level_id,p_difficulty,p_outcome,p_stars,p_lives,least(p_ended_at,now()))
      on conflict(user_id,client_run_id) do nothing;
    if p_outcome='win' then
      insert into public.campaign_progress(user_id,level_id,difficulty,best_stars,best_lives)
      values(caller,p_level_id,p_difficulty,p_stars,p_lives)
      on conflict(user_id,level_id,difficulty) do update set best_stars=greatest(public.campaign_progress.best_stars,excluded.best_stars),
        best_lives=greatest(public.campaign_progress.best_lives,excluded.best_lives),updated_at=now();
    end if;
end $$;

-- Ranked data is readable to authenticated players, but only trusted server functions can write it.
create table if not exists public.ranked_seasons (
    season_id uuid primary key default gen_random_uuid(),
    name text not null,
    starts_at timestamptz not null,
    ends_at timestamptz not null,
    active boolean not null default false,
    policy_version integer not null default 1,
    check(ends_at>starts_at)
);
insert into public.ranked_seasons(season_id,name,starts_at,ends_at,active)
values('00000000-0000-4000-8000-000000000001','Season 1',now(),now()+interval '90 days',true)
on conflict(season_id) do nothing;
create table if not exists public.ranked_ratings (
    season_id uuid not null references public.ranked_seasons(season_id),
    user_id uuid not null references auth.users(id) on delete cascade,
    rating integer not null default 1000 check(rating between 0 and 10000),
    wins integer not null default 0,
    losses integer not null default 0,
    draws integer not null default 0,
    updated_at timestamptz not null default now(),
    primary key(season_id,user_id)
);
create table if not exists public.ranked_matches (
    match_id uuid primary key,
    season_id uuid references public.ranked_seasons(season_id),
    mode text not null check(mode in ('ranked','private')),
    status text not null check(status in ('started','completed','cancelled','disputed')),
    winner_id uuid references auth.users(id),
    duration_seconds integer not null default 0,
    result_payload jsonb not null default '{}'::jsonb,
    started_at timestamptz not null default now(),
    ended_at timestamptz
);
create table if not exists public.ranked_match_players (
    match_id uuid not null references public.ranked_matches(match_id) on delete cascade,
    user_id uuid not null references auth.users(id) on delete cascade,
    side smallint not null check(side in (0,1)),
    outcome text check(outcome in ('win','loss','draw')),
    rating_before integer,
    rating_after integer,
    rating_delta integer,
    primary key(match_id,user_id),
    unique(match_id,side)
);
alter table public.ranked_ratings enable row level security;
alter table public.ranked_matches enable row level security;
alter table public.ranked_match_players enable row level security;
revoke all on public.ranked_seasons,public.ranked_ratings,public.ranked_matches,public.ranked_match_players from anon,authenticated;
grant select on public.ranked_seasons,public.ranked_ratings,public.ranked_matches,public.ranked_match_players to authenticated;
create policy "Read ranked seasons" on public.ranked_seasons for select to authenticated using(true);
create policy "Read leaderboard" on public.ranked_ratings for select to authenticated using(true);
create policy "Read own ranked matches" on public.ranked_matches for select to authenticated using(exists(select 1 from public.ranked_match_players mp where mp.match_id=ranked_matches.match_id and mp.user_id=(select auth.uid())));
create policy "Read own match rows" on public.ranked_match_players for select to authenticated using(user_id=(select auth.uid()));

create or replace function public.list_leaderboard(p_season uuid,p_limit integer default 50,p_offset integer default 0)
returns table(place bigint,user_id uuid,display_name text,rating integer,wins integer,losses integer,draws integer)
language sql stable security definer set search_path = '' as $$
  select row_number() over(order by r.rating desc,r.wins desc,p.display_name_normalized)::bigint,
         r.user_id,p.display_name,r.rating,r.wins,r.losses,r.draws
  from public.ranked_ratings r join public.player_profiles p on p.user_id=r.user_id
  where r.season_id=p_season
  order by r.rating desc,r.wins desc,p.display_name_normalized
  limit greatest(1,least(coalesce(p_limit,50),100)) offset greatest(coalesce(p_offset,0),0)
$$;

-- Friend graph and chat. Conversation membership is checked through a fixed-search-path helper.
create table if not exists public.friend_requests (
    request_id uuid primary key default gen_random_uuid(),
    sender_id uuid not null references auth.users(id) on delete cascade,
    recipient_id uuid not null references auth.users(id) on delete cascade,
    status text not null default 'pending' check(status in ('pending','accepted','declined','cancelled')),
    created_at timestamptz not null default now(),
    responded_at timestamptz,
    check(sender_id<>recipient_id)
);
create unique index if not exists friend_requests_pending_pair on public.friend_requests(sender_id,recipient_id) where status='pending';
create table if not exists public.friendships (
    user_low uuid not null references auth.users(id) on delete cascade,
    user_high uuid not null references auth.users(id) on delete cascade,
    created_at timestamptz not null default now(),
    primary key(user_low,user_high),
    check(user_low<user_high)
);
create table if not exists public.user_blocks (
    blocker_id uuid not null references auth.users(id) on delete cascade,
    blocked_id uuid not null references auth.users(id) on delete cascade,
    created_at timestamptz not null default now(),
    primary key(blocker_id,blocked_id),
    check(blocker_id<>blocked_id)
);
create table if not exists public.conversations (
    conversation_id uuid primary key default gen_random_uuid(),
    kind text not null check(kind in ('world','direct')),
    user_low uuid references auth.users(id) on delete cascade,
    user_high uuid references auth.users(id) on delete cascade,
    created_at timestamptz not null default now(),
    last_message_at timestamptz,
    check((kind='world' and user_low is null and user_high is null) or (kind='direct' and user_low<user_high))
);
create unique index if not exists direct_conversation_pair on public.conversations(user_low,user_high) where kind='direct';
insert into public.conversations(conversation_id,kind) values('00000000-0000-4000-8000-000000000002','world') on conflict(conversation_id) do nothing;
create table if not exists public.conversation_members (
    conversation_id uuid not null references public.conversations(conversation_id) on delete cascade,
    user_id uuid not null references auth.users(id) on delete cascade,
    joined_at timestamptz not null default now(),
    last_read_at timestamptz,
    primary key(conversation_id,user_id)
);
create table if not exists public.messages (
    message_id uuid primary key default gen_random_uuid(),
    conversation_id uuid not null references public.conversations(conversation_id) on delete cascade,
    sender_id uuid not null references auth.users(id) on delete cascade,
    body text not null check(char_length(btrim(body)) between 1 and 1000),
    created_at timestamptz not null default now(),
    moderation_state text not null default 'visible' check(moderation_state in ('visible','hidden','removed'))
);
create index if not exists messages_conversation_cursor on public.messages(conversation_id,created_at desc,message_id desc);
create table if not exists public.user_reports (
    report_id uuid primary key default gen_random_uuid(),
    reporter_id uuid not null references auth.users(id) on delete cascade,
    reported_user_id uuid references auth.users(id) on delete set null,
    message_id uuid references public.messages(message_id) on delete set null,
    category text not null,
    details text not null default '' check(char_length(details)<=2000),
    status text not null default 'open' check(status in ('open','reviewing','resolved','dismissed')),
    created_at timestamptz not null default now()
);
create table if not exists public.player_presence (
    user_id uuid primary key references auth.users(id) on delete cascade,
    last_seen_at timestamptz not null default now(),
    status text not null default 'online' check(status in ('online','away','offline'))
);
create table if not exists public.live_content (
    content_id text primary key,
    content_type text not null check(content_type in ('news','event','feature_flag')),
    version integer not null default 1,
    payload jsonb not null,
    starts_at timestamptz,
    ends_at timestamptz,
    active boolean not null default true,
    updated_at timestamptz not null default now()
);

alter table public.friend_requests enable row level security;
alter table public.friendships enable row level security;
alter table public.user_blocks enable row level security;
alter table public.conversations enable row level security;
alter table public.conversation_members enable row level security;
alter table public.messages enable row level security;
alter table public.user_reports enable row level security;
alter table public.player_presence enable row level security;
alter table public.live_content enable row level security;
revoke all on public.friend_requests,public.friendships,public.user_blocks,public.conversations,public.conversation_members,public.messages,public.user_reports,public.live_content,public.player_presence from anon,authenticated;
grant select on public.friend_requests,public.friendships,public.user_blocks,public.conversations,public.conversation_members,public.messages,public.player_presence to authenticated;
grant insert on public.user_reports to authenticated;
grant select on public.live_content to anon,authenticated;
create policy "Read involved requests" on public.friend_requests for select to authenticated using(sender_id=(select auth.uid()) or recipient_id=(select auth.uid()));
create policy "Read own friendships" on public.friendships for select to authenticated using(user_low=(select auth.uid()) or user_high=(select auth.uid()));
create policy "Read own blocks" on public.user_blocks for select to authenticated using(blocker_id=(select auth.uid()));
create policy "Read conversations" on public.conversations for select to authenticated using(kind='world' or user_low=(select auth.uid()) or user_high=(select auth.uid()));
create policy "Read own conversation membership" on public.conversation_members for select to authenticated using(user_id=(select auth.uid()));
create policy "Read friends presence" on public.player_presence for select to authenticated using(
    user_id=(select auth.uid()) or exists(select 1 from public.friendships f where
      (f.user_low=(select auth.uid()) and f.user_high=player_presence.user_id) or
      (f.user_high=(select auth.uid()) and f.user_low=player_presence.user_id))
);
create policy "Read world and direct messages" on public.messages for select to authenticated using(
    (conversation_id='00000000-0000-4000-8000-000000000002' and moderation_state='visible') or
    exists(select 1 from public.conversation_members cm where cm.conversation_id=messages.conversation_id and cm.user_id=(select auth.uid()))
);
create policy "Send messages to world or own conversation" on public.messages for insert to authenticated with check(
    sender_id=(select auth.uid()) and char_length(btrim(body)) between 1 and 1000 and (
      conversation_id='00000000-0000-4000-8000-000000000002' or
      (exists(select 1 from public.conversation_members cm where cm.conversation_id=messages.conversation_id and cm.user_id=(select auth.uid()))
       and not exists(select 1 from public.conversations c join public.user_blocks b on
         (b.blocker_id=(select auth.uid()) and b.blocked_id=case when c.user_low=(select auth.uid()) then c.user_high else c.user_low end)
         or (b.blocked_id=(select auth.uid()) and b.blocker_id=case when c.user_low=(select auth.uid()) then c.user_high else c.user_low end)
         where c.conversation_id=messages.conversation_id and c.kind='direct'))
    )
);
create policy "Create own reports" on public.user_reports for insert to authenticated with check(reporter_id=(select auth.uid()));
create policy "Read published content" on public.live_content for select to anon,authenticated using(active and (starts_at is null or starts_at<=now()) and (ends_at is null or ends_at>now()));

create or replace function public.search_players(p_query text)
returns table(user_id uuid,display_name text,avatar_id integer)
language sql stable security definer set search_path = '' as $$
  select p.user_id,p.display_name,p.avatar_id from public.player_profiles p
  where auth.uid() is not null and length(btrim(coalesce(p_query,'')))>=3
    and p.display_name_normalized like '%'||lower(btrim(p_query))||'%'
    and p.user_id<>(select auth.uid())
    and not exists(select 1 from public.user_blocks b where b.blocker_id=(select auth.uid()) and b.blocked_id=p.user_id)
    and not exists(select 1 from public.user_blocks b where b.blocker_id=p.user_id and b.blocked_id=(select auth.uid()))
  order by p.display_name_normalized limit 20
$$;

create or replace function public.send_friend_request(p_recipient uuid)
returns uuid language plpgsql security definer set search_path = '' as $$
declare caller uuid:=auth.uid(); created_id uuid;
begin
  if caller is null or p_recipient is null or caller=p_recipient then raise exception 'INVALID_RECIPIENT' using errcode='22023'; end if;
  if exists(select 1 from public.user_blocks b where (b.blocker_id=caller and b.blocked_id=p_recipient) or (b.blocker_id=p_recipient and b.blocked_id=caller)) then raise exception 'USER_BLOCKED' using errcode='P0001'; end if;
  if exists(select 1 from public.friendships f where f.user_low=least(caller,p_recipient) and f.user_high=greatest(caller,p_recipient)) then raise exception 'ALREADY_FRIENDS' using errcode='P0001'; end if;
  insert into public.friend_requests(sender_id,recipient_id) values(caller,p_recipient) returning request_id into created_id;
  return created_id;
exception when unique_violation then raise exception 'REQUEST_ALREADY_PENDING' using errcode='23505';
end $$;

create or replace function public.respond_friend_request(p_request uuid,p_accept boolean)
returns void language plpgsql security definer set search_path = '' as $$
declare caller uuid:=auth.uid(); req public.friend_requests;
begin
  select * into req from public.friend_requests where request_id=p_request and recipient_id=caller and status='pending' for update;
  if not found then raise exception 'REQUEST_NOT_FOUND' using errcode='P0002'; end if;
  if p_accept and exists(select 1 from public.user_blocks b where
      (b.blocker_id=caller and b.blocked_id=req.sender_id) or (b.blocker_id=req.sender_id and b.blocked_id=caller)) then
    raise exception 'USER_BLOCKED' using errcode='P0001';
  end if;
  update public.friend_requests set status=case when p_accept then 'accepted' else 'declined' end,responded_at=now() where request_id=p_request;
  if p_accept then
    insert into public.friendships(user_low,user_high) values(least(req.sender_id,req.recipient_id),greatest(req.sender_id,req.recipient_id)) on conflict do nothing;
    insert into public.conversations(kind,user_low,user_high) values('direct',least(req.sender_id,req.recipient_id),greatest(req.sender_id,req.recipient_id)) on conflict do nothing;
  end if;
end $$;

create or replace function public.open_direct_conversation(p_friend uuid)
returns uuid language plpgsql security definer set search_path = '' as $$
declare caller uuid:=auth.uid(); conversation uuid;
begin
  if caller is null or p_friend is null or caller=p_friend then raise exception 'INVALID_RECIPIENT' using errcode='22023'; end if;
  if exists(select 1 from public.user_blocks b where (b.blocker_id=caller and b.blocked_id=p_friend) or (b.blocker_id=p_friend and b.blocked_id=caller)) then raise exception 'USER_BLOCKED' using errcode='P0001'; end if;
  if not exists(select 1 from public.friendships f where f.user_low=least(caller,p_friend) and f.user_high=greatest(caller,p_friend)) then raise exception 'NOT_FRIENDS' using errcode='P0001'; end if;
  insert into public.conversations(kind,user_low,user_high) values('direct',least(caller,p_friend),greatest(caller,p_friend))
  on conflict(user_low,user_high) where kind='direct' do update set user_low=excluded.user_low returning conversation_id into conversation;
  insert into public.conversation_members(conversation_id,user_id) values(conversation,caller),(conversation,p_friend) on conflict do nothing;
  return conversation;
end $$;

create or replace function public.list_friends()
returns table(user_id uuid,display_name text,avatar_id integer,presence text,last_seen_at timestamptz)
language sql stable security definer set search_path = '' as $$
  select p.user_id,p.display_name,p.avatar_id,
         case when pr.status='online' and pr.last_seen_at>now()-interval '90 seconds' then 'online'
              when pr.status='away' and pr.last_seen_at>now()-interval '90 seconds' then 'away' else 'offline' end,
         pr.last_seen_at
  from public.friendships f
  join public.player_profiles p on p.user_id=case when f.user_low=(select auth.uid()) then f.user_high else f.user_low end
  left join public.player_presence pr on pr.user_id=p.user_id
  where f.user_low=(select auth.uid()) or f.user_high=(select auth.uid())
  order by (coalesce(pr.status,'offline')='online') desc, p.display_name_normalized
$$;

create or replace function public.list_friend_requests()
returns table(request_id uuid,other_user_id uuid,display_name text,avatar_id integer,direction text,created_at timestamptz)
language sql stable security definer set search_path = '' as $$
  select r.request_id,p.user_id,p.display_name,p.avatar_id,
         case when r.sender_id=(select auth.uid()) then 'sent' else 'received' end,r.created_at
  from public.friend_requests r
  join public.player_profiles p on p.user_id=case when r.sender_id=(select auth.uid()) then r.recipient_id else r.sender_id end
  where (r.sender_id=(select auth.uid()) or r.recipient_id=(select auth.uid())) and r.status='pending'
  order by r.created_at desc limit 100
$$;

create or replace function public.send_game_message(p_conversation uuid,p_body text)
returns uuid language plpgsql security definer set search_path = '' as $$
declare caller uuid:=auth.uid(); result_id uuid; target public.conversations;
begin
  if caller is null then raise exception 'AUTH_REQUIRED' using errcode='28000'; end if;
  if char_length(btrim(coalesce(p_body,''))) not between 1 and 1000 then raise exception 'INVALID_MESSAGE' using errcode='22023'; end if;
  select * into target from public.conversations where conversation_id=p_conversation;
  if not found then raise exception 'CONVERSATION_NOT_FOUND' using errcode='P0002'; end if;
  if target.kind='direct' then
    if caller not in (target.user_low,target.user_high) then raise exception 'NOT_A_MEMBER' using errcode='42501'; end if;
    if exists(select 1 from public.user_blocks b where (b.blocker_id=caller and b.blocked_id=case when target.user_low=caller then target.user_high else target.user_low end)
      or (b.blocked_id=caller and b.blocker_id=case when target.user_low=caller then target.user_high else target.user_low end)) then
      raise exception 'USER_BLOCKED' using errcode='P0001';
    end if;
    insert into public.conversation_members(conversation_id,user_id) values(p_conversation,target.user_low),(p_conversation,target.user_high) on conflict do nothing;
  end if;
  insert into public.messages(conversation_id,sender_id,body) values(p_conversation,caller,btrim(p_body)) returning message_id into result_id;
  update public.conversations set last_message_at=now() where conversation_id=p_conversation;
  return result_id;
end $$;

create or replace function public.set_avatar_id(p_avatar integer)
returns void language plpgsql security definer set search_path = '' as $$
begin
  if auth.uid() is null then raise exception 'AUTH_REQUIRED' using errcode='28000'; end if;
  if p_avatar not between 0 and 9 then raise exception 'INVALID_AVATAR' using errcode='22023'; end if;
  update public.player_profiles set avatar_id=p_avatar,updated_at=now() where user_id=(select auth.uid());
  if not found then raise exception 'PROFILE_NOT_FOUND' using errcode='P0002'; end if;
end $$;

create or replace function public.mark_conversation_read(p_conversation uuid)
returns void language sql security definer set search_path = '' as $$
  update public.conversation_members set last_read_at=now() where conversation_id=p_conversation and user_id=(select auth.uid())
$$;

create or replace function public.block_player(p_target uuid)
returns void language plpgsql security definer set search_path = '' as $$
declare caller uuid:=auth.uid();
begin
  if caller is null or p_target is null or caller=p_target then raise exception 'INVALID_TARGET' using errcode='22023'; end if;
  insert into public.user_blocks(blocker_id,blocked_id) values(caller,p_target) on conflict do nothing;
  delete from public.friendships where user_low=least(caller,p_target) and user_high=greatest(caller,p_target);
  update public.friend_requests set status='cancelled',responded_at=now()
    where status='pending' and ((sender_id=caller and recipient_id=p_target) or (sender_id=p_target and recipient_id=caller));
end $$;

create or replace function public.update_presence(p_status text default 'online')
returns void language plpgsql security definer set search_path = '' as $$
declare caller uuid:=auth.uid();
begin
  if caller is null or p_status not in ('online','away','offline') then raise exception 'INVALID_PRESENCE' using errcode='22023'; end if;
  insert into public.player_presence(user_id,last_seen_at,status) values(caller,now(),p_status)
  on conflict(user_id) do update set last_seen_at=now(),status=excluded.status;
end $$;

revoke all on function public.initialize_player_data() from public,anon,authenticated;
revoke all on function public.shop_purchase(text,uuid),public.shop_equip(text),public.shop_consume(text,uuid),public.save_campaign_run(uuid,text,smallint,text,smallint,integer,timestamptz),public.search_players(text),public.list_leaderboard(uuid,integer,integer),public.send_friend_request(uuid),public.respond_friend_request(uuid,boolean),public.open_direct_conversation(uuid),public.list_friends(),public.list_friend_requests(),public.send_game_message(uuid,text),public.set_avatar_id(integer),public.mark_conversation_read(uuid),public.block_player(uuid),public.update_presence(text) from public,anon;
grant execute on function public.shop_purchase(text,uuid),public.shop_equip(text),public.shop_consume(text,uuid),public.save_campaign_run(uuid,text,smallint,text,smallint,integer,timestamptz),public.search_players(text),public.list_leaderboard(uuid,integer,integer),public.send_friend_request(uuid),public.respond_friend_request(uuid,boolean),public.open_direct_conversation(uuid),public.list_friends(),public.list_friend_requests(),public.send_game_message(uuid,text),public.set_avatar_id(integer),public.mark_conversation_read(uuid),public.block_player(uuid),public.update_presence(text) to authenticated;

-- Never grant execute on this RPC to authenticated/anon clients. Deploy a trusted server function
-- for result verification before competitive Elo is enabled.
create or replace function public.record_ranked_result(p_match_id uuid,p_season_id uuid,p_winner uuid,p_players jsonb,p_duration integer)
returns void language plpgsql security definer set search_path = '' as $$
declare first_player uuid; second_player uuid; before_a integer; before_b integer; after_a integer; after_b integer; result_a text; result_b text;
begin
  if jsonb_typeof(p_players)<>'array' or jsonb_array_length(p_players)<>2 then raise exception 'INVALID_MATCH_RESULT' using errcode='22023'; end if;
  first_player := (p_players->0->>'user_id')::uuid; second_player := (p_players->1->>'user_id')::uuid;
  if first_player=second_player or p_winner is null or p_winner not in (first_player,second_player) then raise exception 'INVALID_MATCH_RESULT' using errcode='22023'; end if;
  if exists(select 1 from public.ranked_matches where match_id=p_match_id) then return; end if;
  insert into public.ranked_ratings(season_id,user_id) values(p_season_id,first_player),(p_season_id,second_player) on conflict do nothing;
  select rating into before_a from public.ranked_ratings where season_id=p_season_id and user_id=first_player for update;
  select rating into before_b from public.ranked_ratings where season_id=p_season_id and user_id=second_player for update;
  after_a:=greatest(0,before_a+case when p_winner=first_player then 20 else -20 end);
  after_b:=greatest(0,before_b+case when p_winner=second_player then 20 else -20 end);
  result_a:=case when p_winner=first_player then 'win' else 'loss' end;
  result_b:=case when p_winner=second_player then 'win' else 'loss' end;
  insert into public.ranked_matches(match_id,season_id,mode,status,winner_id,duration_seconds,result_payload,ended_at)
  values(p_match_id,p_season_id,'ranked','completed',p_winner,greatest(0,p_duration),p_players,now());
  insert into public.ranked_match_players(match_id,user_id,side,outcome,rating_before,rating_after,rating_delta)
  values(p_match_id,first_player,0,result_a,before_a,after_a,after_a-before_a),(p_match_id,second_player,1,result_b,before_b,after_b,after_b-before_b);
  update public.ranked_ratings set rating=after_a,wins=wins+(result_a='win')::int,losses=losses+(result_a='loss')::int,updated_at=now() where season_id=p_season_id and user_id=first_player;
  update public.ranked_ratings set rating=after_b,wins=wins+(result_b='win')::int,losses=losses+(result_b='loss')::int,updated_at=now() where season_id=p_season_id and user_id=second_player;
end $$;
revoke all on function public.record_ranked_result(uuid,uuid,uuid,jsonb,integer) from public,anon,authenticated;
grant execute on function public.record_ranked_result(uuid,uuid,uuid,jsonb,integer) to service_role;

-- Realtime delivery is optional and still protected by the table RLS policies.
do $$ begin
  if not exists(select 1 from pg_publication_tables where pubname='supabase_realtime' and schemaname='public' and tablename='messages') then
    alter publication supabase_realtime add table public.messages;
  end if;
exception when undefined_object then null;
end $$;
