create function public.vnpay_cancel_topup(p_id uuid, p_user uuid, p_merchant text)
returns boolean language sql security definer set search_path = '' as $$
    with cancelled as (
        update public.vnpay_topup_orders set status = 'cancelled'
        where id = p_id and user_id = p_user and merchant = p_merchant
          and status = 'pending' and expires_at > now()
        returning id
    ) select exists(select 1 from cancelled);
$$;

revoke all on function public.vnpay_cancel_topup(uuid,uuid,text) from public, anon, authenticated;
grant execute on function public.vnpay_cancel_topup(uuid,uuid,text) to service_role;
