-- Apply after together.sql. A separate phone credential can read/write this room only.
alter table duo_private.cabin
 add column mobile_hash text,
 add column mobile_ticket text,
 add column mobile_expires timestamptz,
 add column mobile_box text;

create function duo_private.clear_mobile() returns trigger
language plpgsql security invoker set search_path='' as $$
begin
 if new.guest_hash is distinct from old.guest_hash then
  new.mobile_hash=null; new.mobile_ticket=null; new.mobile_expires=null; new.mobile_box=null;
 end if;
 return new;
end $$;
revoke all on function duo_private.clear_mobile() from public,anon,authenticated;
create trigger forget_mobile before update of guest_hash on duo_private.cabin
 for each row execute function duo_private.clear_mobile();

create function duo_private.pocket(op text, authkey text, ticket text, expected bigint, payload text)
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
 if room.guest_hash is null then return jsonb_build_object('error','denied'); end if;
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
create function public.camp_pocket(op text, authkey text, ticket text default '', expected bigint default -1, payload text default '')
returns jsonb language sql security invoker set search_path='' as $$
 select duo_private.pocket(op,authkey,ticket,expected,payload)
$$;
revoke all on function public.camp_pocket(text,text,text,bigint,text) from public,anon,authenticated;
grant execute on function public.camp_pocket(text,text,text,bigint,text) to anon;
notify pgrst, 'reload schema';
