-- Bind a single camp to the double SHA-256 digest of the private pairing code with the app's domain prefix.
create table public.camp_sync (
  slot smallint primary key check (slot=1),
  revision bigint not null default 0 check (revision>=0),
  envelope text not null default '',
  constraint camp_ciphertext check (
    (revision=0 and envelope='') or
    (revision>0 and octet_length(envelope) between 60 and 12582912 and left(envelope,4)='MH2.')
  )
);
alter table public.camp_sync enable row level security;
revoke all on public.camp_sync from public, anon, authenticated;
insert into public.camp_sync(slot) values(1);
grant select(slot,revision,envelope), update(revision,envelope) on public.camp_sync to anon;
create policy paired_read on public.camp_sync for select to anon using (
 (select encode(sha256(convert_to(coalesce(nullif(current_setting('request.headers',true),'')::jsonb ->> 'x-camp-access',''),'UTF8')),'hex')) = '__PAIR_DIGEST__'
);
create policy paired_write on public.camp_sync for update to anon using (
 (select encode(sha256(convert_to(coalesce(nullif(current_setting('request.headers',true),'')::jsonb ->> 'x-camp-access',''),'UTF8')),'hex')) = '__PAIR_DIGEST__'
) with check (
 slot=1 and (select encode(sha256(convert_to(coalesce(nullif(current_setting('request.headers',true),'')::jsonb ->> 'x-camp-access',''),'UTF8')),'hex')) = '__PAIR_DIGEST__'
);
create function public.camp_next_revision() returns trigger language plpgsql security invoker set search_path='' as $$
begin
 if new.revision <> old.revision + 1 then raise exception 'Invalid revision'; end if;
 return new;
end; $$;
revoke all on function public.camp_next_revision() from public, anon, authenticated;
create trigger camp_guard before update on public.camp_sync for each row execute function public.camp_next_revision();
notify pgrst, 'reload schema';
