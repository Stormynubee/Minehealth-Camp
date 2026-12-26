-- Replace only the owner digest before applying in a fresh Supabase project.
-- PostgREST exposes the invoker wrapper. No role can read the private table directly.
create schema duo_private;
revoke all on schema duo_private from public, anon, authenticated;
create table duo_private.cabin (
  singleton boolean primary key default true check (singleton),
  owner_hash text not null,
  guest_hash text,
  ticket_hash text,
  expires timestamptz,
  rev bigint not null default 0,
  body text not null default ''
);
alter table duo_private.cabin enable row level security;
revoke all on duo_private.cabin from public, anon, authenticated;
insert into duo_private.cabin(owner_hash) values ('__DUO_OWNER_DIGEST__');

create function duo_private.exchange(op text, authkey text, ticket text, expected bigint, payload text)
returns jsonb language plpgsql security definer set search_path = '' as $$
declare
  room duo_private.cabin%rowtype;
  fingerprint text;
  host boolean;
  member boolean;
begin
  if authkey is null or authkey !~ '^[a-f0-9]{64}$' then
    return jsonb_build_object('error','denied');
  end if;
  fingerprint := encode(sha256(convert_to(authkey, 'UTF8')), 'hex');
  if op='read' then
    select * into strict room from duo_private.cabin where singleton;
  else
    select * into strict room from duo_private.cabin where singleton for update;
  end if;
  host := room.owner_hash=fingerprint;
  member := coalesce(room.guest_hash=fingerprint,false);
  if op='join' and not member then
    if host or room.guest_hash is not null or room.ticket_hash is null or
       ticket is null or ticket !~ '^[a-f0-9]{64}$' or
       room.ticket_hash<>encode(sha256(convert_to(ticket,'UTF8')),'hex') or room.expires<=now() then
      return jsonb_build_object('error','denied');
    end if;
    update duo_private.cabin set guest_hash=fingerprint,ticket_hash=null,expires=null,rev=rev+1
      where singleton returning * into room;
  elsif not host and not member then
    return jsonb_build_object('error','denied');
  elsif op='invite' and host then
    if room.guest_hash is not null then return jsonb_build_object('error','paired'); end if;
    if ticket is null or ticket !~ '^[a-f0-9]{64}$' then return jsonb_build_object('error','ticket'); end if;
    update duo_private.cabin set ticket_hash=encode(sha256(convert_to(ticket,'UTF8')),'hex'),
      expires=now()+interval '15 minutes', rev=rev+1, body=''
      where singleton returning * into room;
  elsif op='write' then
    if room.guest_hash is null then return jsonb_build_object('error','unpaired'); end if;
    if expected is distinct from room.rev then return jsonb_build_object('error','conflict'); end if;
    if payload is null or octet_length(payload) not between 60 and 1048576 or left(payload,4)<>'MH2.' then
      return jsonb_build_object('error','size');
    end if;
    update duo_private.cabin set body=payload,rev=rev+1 where singleton returning * into room;
  elsif op='close' then
    if expected is distinct from room.rev then return jsonb_build_object('error','conflict'); end if;
    update duo_private.cabin set guest_hash=null,ticket_hash=null,body='',expires=null,rev=rev+1
      where singleton returning * into room;
  elsif op is null or op not in ('read','join') then
    return jsonb_build_object('error','op');
  end if;
  return jsonb_build_object('rev',room.rev,'paired',room.guest_hash is not null,'expires',room.expires,
    'body',case when op in ('read','join') and expected is distinct from room.rev then room.body else null end);
end $$;
revoke all on function duo_private.exchange(text,text,text,bigint,text) from public,anon,authenticated;
grant usage on schema duo_private to anon;
grant execute on function duo_private.exchange(text,text,text,bigint,text) to anon;
create function public.camp_duo(op text, authkey text, ticket text default '', expected bigint default -1, payload text default '')
returns jsonb language sql security invoker set search_path='' as $$
  select duo_private.exchange(op,authkey,ticket,expected,payload)
$$;
revoke all on function public.camp_duo(text,text,text,bigint,text) from public,anon,authenticated;
grant execute on function public.camp_duo(text,text,text,bigint,text) to anon;
notify pgrst, 'reload schema';
