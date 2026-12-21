alter table public.vnpay_topup_orders
    alter column expires_at set default date_trunc('second', now()) + interval '2 minutes';
