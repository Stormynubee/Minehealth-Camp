-- Apply once after together.sql and pocket.sql. No owner or invite secrets in source.
alter table duo_private.cabin
  add column android_hash text,
  add column setup_hash text,
  add column setup_until timestamptz,
  add column android_room boolean not null default false;

create or replace function duo_private.exchange(op text, authkey text, ticket text, expected bigint, payload text)
returns jsonb language plpgsql security definer set search_path = '' as $$
declare
  room duo_private.cabin%rowtype;
  fingerprint text;
  host boolean;
  android boolean;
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
  android := coalesce(room.android_hash=fingerprint,false);
  host := room.owner_hash=fingerprint;
  -- Only the original protected PC can issue a grant. An unclaimed grant
  -- never displaces the current device. A lost activation reply is retryable.
  if op='setup' and host then
    if ticket is null or ticket !~ '^[a-f0-9]{64}$' then return jsonb_build_object('error','ticket'); end if;
    if room.android_room and (room.guest_hash is not null or room.expires>now()) then
      return jsonb_build_object('error','busy');
    end if;
    update duo_private.cabin set setup_hash=encode(sha256(convert_to(ticket,'UTF8')),'hex'),
      setup_until=now()+interval '24 hours' where singleton returning * into room;
    return jsonb_build_object('rev',room.rev,'expires',room.setup_until);
  elsif op='activate' then
    if android then return jsonb_build_object('rev',room.rev); end if;
    if host or fingerprint is not distinct from room.guest_hash or fingerprint is not distinct from room.mobile_hash
       or room.setup_hash is null or room.setup_until is null or room.setup_until<=now()
       or room.setup_hash is distinct from encode(sha256(convert_to(ticket,'UTF8')),'hex') then
      return jsonb_build_object('error','denied');
    end if;
    if room.android_room and (room.guest_hash is not null or room.expires>now()) then
      return jsonb_build_object('error','busy');
    end if;
    update duo_private.cabin set android_hash=fingerprint, setup_hash=null, setup_until=null where singleton;
    return jsonb_build_object('rev',room.rev);
  end if;
  -- Pin the host to the device that started this room. The other host
  -- cannot read or close it, or replace a pending invite.
  if host or android then
    if op='join' then return jsonb_build_object('error','denied'); end if;
    if op='invite' then
      if room.android_room<>android and room.expires>now() then return jsonb_build_object('error','busy'); end if;
    elsif room.android_room<>android then
      return jsonb_build_object('error','denied');
    end if;
    host := true;
  end if;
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
    update duo_private.cabin set android_room=android,ticket_hash=encode(sha256(convert_to(ticket,'UTF8')),'hex'),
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
    update duo_private.cabin set android_room=false,guest_hash=null,ticket_hash=null,body='',expires=null,rev=rev+1
      where singleton returning * into room;
  elsif op is null or op not in ('read','join') then
    return jsonb_build_object('error','op');
  end if;
  return jsonb_build_object('rev',room.rev,'paired',room.guest_hash is not null,'expires',room.expires,
    'body',case when op in ('read','join') and expected is distinct from room.rev then room.body else null end);
end $$;
revoke all on function duo_private.exchange(text,text,text,bigint,text) from public,anon,authenticated;
grant execute on function duo_private.exchange(text,text,text,bigint,text) to anon;

-- Keep the extra PHONE link exclusive to PC-hosted sessions.
create or replace function duo_private.pocket(op text, authkey text, ticket text, expected bigint, payload text)
returns jsonb language plpgsql security definer set search_path='' as $$
declare
 room duo_private.cabin%rowtype;
 fp text;
 host boolean;
 mobile boolean;
 proof text;
begin
 if authkey is null or authkey !~ '^[a-f0-9]{64}$' then return jsonb_build_object('error','denied'); end if;
 fp=encode(sha256(convert_to(authkey,'UTF8')),'hex');
 if op in ('read','status') then
  select * into strict room from duo_private.cabin where singleton;
 else
  select * into strict room from duo_private.cabin where singleton for update;
 end if;
 host=room.owner_hash=fp;
 mobile=coalesce(room.mobile_hash=fp,false);
 if room.android_room or room.guest_hash is null then return jsonb_build_object('error','denied'); end if;
 if op='issue' and host then
  if room.mobile_hash is not null then return jsonb_build_object('error','paired'); end if;
  if ticket is null or ticket !~ '^[a-f0-9]{64}$' or payload is null or left(payload,4)<>'MH2.' or octet_length(payload) not between 60 and 512 then return jsonb_build_object('error','invalid'); end if;
  update duo_private.cabin set mobile_ticket=encode(sha256(convert_to(ticket,'UTF8')),'hex'),
    mobile_expires=now()+interval '10 minutes',mobile_box=payload where singleton returning * into room;
 elsif op='claim' and not host and fp<>room.guest_hash then
  proof=encode(sha256(convert_to(ticket,'UTF8')),'hex');
  if room.mobile_ticket is null or room.mobile_ticket is distinct from proof or room.mobile_expires<=now() or
     (room.mobile_hash is not null and not mobile) then return jsonb_build_object('error','denied'); end if;
  update duo_private.cabin set mobile_hash=fp where singleton returning * into room;
 elsif op='ack' and mobile then
  update duo_private.cabin set mobile_ticket=null,mobile_expires=null,mobile_box=null where singleton returning * into room;
 elsif op='revoke' and (host or mobile) then
  update duo_private.cabin set mobile_hash=null,mobile_ticket=null,mobile_expires=null,mobile_box=null where singleton returning * into room;
 elsif op='write' and mobile then
  if expected is distinct from room.rev then return jsonb_build_object('error','conflict'); end if;
  if payload is null or octet_length(payload) not between 60 and 1048576 or left(payload,4)<>'MH2.' then return jsonb_build_object('error','size'); end if;
  update duo_private.cabin set body=payload,rev=rev+1 where singleton returning * into room;
 elsif (op='status' and host) or (op='read' and mobile) then null;
 else return jsonb_build_object('error','denied');
 end if;
 return jsonb_build_object('rev',room.rev,'paired',true,'linked',room.mobile_hash is not null,
   'expires',room.mobile_expires,'box',case when op='claim' then room.mobile_box end,
   'body',case when op in ('read','claim') and expected is distinct from room.rev then room.body end);
end $$;
revoke all on function duo_private.pocket(text,text,text,bigint,text) from public,anon,authenticated;
grant execute on function duo_private.pocket(text,text,text,bigint,text) to anon;
notify pgrst, 'reload schema';
