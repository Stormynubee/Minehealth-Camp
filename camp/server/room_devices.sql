-- Apply after android_host.sql. Preserve existing links and private grants.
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
 host=case when room.android_room then coalesce(room.android_hash=fp,false) else room.owner_hash=fp end;
 mobile=coalesce(room.mobile_hash=fp,false);
 if room.guest_hash is null then return jsonb_build_object('error','denied'); end if;
 if op='issue' and host then
  if room.mobile_hash is not null then return jsonb_build_object('error','paired'); end if;
  if ticket is null or ticket !~ '^[a-f0-9]{64}$' or payload is null or left(payload,4)<>'MH2.' or octet_length(payload) not between 60 and 512 then return jsonb_build_object('error','invalid'); end if;
  update duo_private.cabin set mobile_ticket=encode(sha256(convert_to(ticket,'UTF8')),'hex'),
    mobile_expires=now()+interval '10 minutes',mobile_box=payload where singleton returning * into room;
 elsif (op='claim' and not room.android_room and not host and fp<>room.guest_hash)
    or (op='claim_pc' and room.android_room and room.owner_hash=fp) then
  -- The original PC authenticates the claim. Only its fresh per-link
  -- credential may subsequently read, write or revoke this link.
  if op='claim_pc' then
   if payload is null or payload !~ '^[a-f0-9]{64}$' or payload in (room.guest_hash,room.owner_hash,room.android_hash)
    then return jsonb_build_object('error','denied'); end if;
   fp=payload;
   mobile=coalesce(room.mobile_hash=fp,false);
  end if;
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
   'expires',room.mobile_expires,'box',case when op in ('claim','claim_pc') then room.mobile_box end,
   'body',case when op in ('read','claim','claim_pc') and expected is distinct from room.rev then room.body end);
end $$;
revoke all on function duo_private.pocket(text,text,text,bigint,text) from public,anon,authenticated;
grant execute on function duo_private.pocket(text,text,text,bigint,text) to anon;
notify pgrst, 'reload schema';
