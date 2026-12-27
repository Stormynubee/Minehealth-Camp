-- Optional internet pairing for the dedicated Boss Trail relay.
-- The existing snapshot policy authenticates the issuing device.
create table public.camp_phone_qr (
 slot smallint primary key check (slot=1),
 ticket text not null check (ticket ~ '^[0-9a-f]{64}$'),
 box text not null check (left(box,4)='MH2.' and octet_length(box) between 60 and 1024),
 expires timestamptz not null
);
alter table public.camp_phone_qr enable row level security;
revoke all on public.camp_phone_qr from public,anon,authenticated;
grant select,insert(slot,ticket,box),update(slot,ticket,box),delete on public.camp_phone_qr to anon;

create function public.camp_qr_expiry() returns trigger language plpgsql security invoker set search_path='' as $$
begin
 new.expires=clock_timestamp()+interval '2 minutes';
 return new;
end;
$$;
revoke all on function public.camp_qr_expiry() from public,anon,authenticated;
create trigger qr_expiry before insert or update on public.camp_phone_qr
 for each row execute function public.camp_qr_expiry();

create policy issue on public.camp_phone_qr for insert to anon
 with check (exists(select slot from public.camp_boss_sync where slot=1));
create policy replace_qr on public.camp_phone_qr for update to anon
 using (exists(select slot from public.camp_boss_sync where slot=1))
 with check (exists(select slot from public.camp_boss_sync where slot=1));
-- The scanner sends a derived claim value, never the QR decryption key.
-- DELETE ... RETURNING redeems the ticket exactly once.
create policy scan_read on public.camp_phone_qr for select to anon using (
 exists(select slot from public.camp_boss_sync where slot=1) or
 expires>now() and ticket=(select encode(sha256(convert_to(coalesce(nullif(current_setting('request.headers',true),'')::jsonb->>'x-camp-claim',''),'UTF8')),'hex'))
);
create policy scan_claim on public.camp_phone_qr for delete to anon using (
 expires>now() and ticket=(select encode(sha256(convert_to(coalesce(nullif(current_setting('request.headers',true),'')::jsonb->>'x-camp-claim',''),'UTF8')),'hex'))
);
notify pgrst, 'reload schema';
