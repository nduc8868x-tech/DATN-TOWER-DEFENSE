create table public.vnpay_topup_orders (
    id uuid primary key default gen_random_uuid(),
    user_id uuid not null references auth.users(id) on delete cascade,
    amount_vnd integer not null,
    gems integer not null,
    merchant text not null,
    status text not null default 'pending' check (status in ('pending','credited','failed','cancelled','expired','review')),
    transaction_no text,
    created_at timestamptz not null default date_trunc('second', now()),
    expires_at timestamptz not null default date_trunc('second', now()) + interval '15 minutes',
    last_query_at timestamptz,
    credited_at timestamptz,
    unique (merchant, transaction_no),
    check ((amount_vnd,gems) in ((20000,100),(50000,250),(100000,500),(200000,1000),(500000,2500)))
);
create index vnpay_topup_orders_user_recent on public.vnpay_topup_orders (user_id, created_at desc);

-- A request ID also points to orders reused from another click or device.
create table public.vnpay_topup_requests (
    user_id uuid not null references auth.users(id) on delete cascade,
    request_id uuid not null,
    order_id uuid not null references public.vnpay_topup_orders(id) on delete cascade,
    primary key (user_id, request_id)
);

alter table public.vnpay_topup_orders enable row level security;
alter table public.vnpay_topup_requests enable row level security;
revoke all on public.vnpay_topup_orders, public.vnpay_topup_requests from public, anon, authenticated;
grant select on public.vnpay_topup_orders to service_role;

create function public.vnpay_create_topup(p_user uuid, p_request uuid, p_amount integer, p_merchant text)
returns public.vnpay_topup_orders language plpgsql security definer set search_path = '' as $$
declare
    v_order public.vnpay_topup_orders;
    v_gems integer := case p_amount when 20000 then 100 when 50000 then 250 when 100000 then 500
                                    when 200000 then 1000 when 500000 then 2500 end;
begin
    if v_gems is null or p_user is null or p_request is null or p_merchant is null then
        raise exception 'INVALID_TOPUP_REQUEST';
    end if;
    perform pg_catalog.pg_advisory_xact_lock(pg_catalog.hashtextextended(p_user::text, 104));

    select o.* into v_order from public.vnpay_topup_requests r
    join public.vnpay_topup_orders o on o.id = r.order_id
    where r.user_id = p_user and r.request_id = p_request;
    if found then
        if v_order.amount_vnd <> p_amount or v_order.merchant <> p_merchant then
            raise exception 'TOPUP_REQUEST_REUSED';
        end if;
        return v_order;
    end if;

    select * into v_order from public.vnpay_topup_orders
    where user_id = p_user and merchant = p_merchant and amount_vnd = p_amount
      and status = 'pending' and expires_at > now()
    order by created_at desc limit 1 for update;
    if not found then
        insert into public.vnpay_topup_orders (user_id, merchant, amount_vnd, gems)
        values (p_user, p_merchant, p_amount, v_gems) returning * into v_order;
    end if;
    insert into public.vnpay_topup_requests values (p_user, p_request, v_order.id);
    return v_order;
end $$;

create function public.vnpay_claim_topup_query(p_id uuid, p_user uuid, p_merchant text)
returns boolean language sql security definer set search_path = '' as $$
    with claimed as (
        update public.vnpay_topup_orders set last_query_at = now()
        where id = p_id and user_id = p_user and merchant = p_merchant and status in ('pending','expired')
          and created_at <= now() - interval '15 seconds' and created_at > now() - interval '24 hours'
          and (last_query_at is null or last_query_at < now() - interval '60 seconds')
        returning id
    ) select exists(select 1 from claimed);
$$;

create function public.vnpay_record_topup(p_id uuid, p_merchant text, p_scaled_amount bigint,
    p_transaction text, p_outcome text, p_paid_at timestamptz)
returns text language plpgsql security definer set search_path = '' as $$
declare
    v_order public.vnpay_topup_orders;
begin
    select * into v_order from public.vnpay_topup_orders where id = p_id and merchant = p_merchant for update;
    if not found then return '01'; end if;
    if p_scaled_amount is distinct from v_order.amount_vnd::bigint * 100 then return '04'; end if;
    if p_outcome is null or p_outcome not in ('credited','cancelled','failed','expired','review') then return '99'; end if;
    if v_order.status = 'credited' then
        if p_outcome = 'credited' and p_transaction is distinct from v_order.transaction_no then return '99'; end if;
        return '02';
    end if;

    if p_outcome <> 'credited' then
        if v_order.status = p_outcome then return '02'; end if;
        if v_order.status <> 'pending' and p_outcome <> 'review' then return '02'; end if;
        update public.vnpay_topup_orders set status = p_outcome where id = p_id;
        return '00';
    end if;

    if p_transaction is null or p_transaction !~ '^[0-9]{1,15}$' or p_transaction ~ '^0+$'
       or p_paid_at is null or p_paid_at < v_order.created_at or p_paid_at > v_order.expires_at then
        update public.vnpay_topup_orders set status = 'review' where id = p_id;
        return '99';
    end if;

    begin
        update public.vnpay_topup_orders
        set status = 'credited', transaction_no = p_transaction, credited_at = now() where id = p_id;
    exception when unique_violation then
        update public.vnpay_topup_orders set status = 'review' where id = p_id;
        return '99';
    end;

    insert into public.wallets (user_id, currency_id, balance)
    values (v_order.user_id, 'gems', v_order.gems)
    on conflict (user_id, currency_id) do update
    set balance = public.wallets.balance + excluded.balance, updated_at = now();

    insert into public.wallet_ledger (user_id, currency_id, delta, reason, reference_id, idempotency_key)
    values (v_order.user_id, 'gems', v_order.gems, 'vnpay_sandbox_topup', p_id::text, p_id);
    return '00';
end $$;

revoke all on function public.vnpay_create_topup(uuid,uuid,integer,text),
    public.vnpay_claim_topup_query(uuid,uuid,text), public.vnpay_record_topup(uuid,text,bigint,text,text,timestamptz)
    from public, anon, authenticated;
grant execute on function public.vnpay_create_topup(uuid,uuid,integer,text),
    public.vnpay_claim_topup_query(uuid,uuid,text), public.vnpay_record_topup(uuid,text,bigint,text,text,timestamptz)
    to service_role;
