-- Run in the SQL editor after room_devices.sql. All fixture rows roll back.
do $test$
declare
  pc text := encode(sha256(convert_to(gen_random_uuid()::text,'UTF8')),'hex');
  device text := repeat('b',64);
  guest text := repeat('c',64);
  other text := repeat('d',64);
  setup text := repeat('e',64);
  invite text := repeat('f',64);
  r jsonb;
begin
 begin
  update duo_private.cabin set owner_hash=encode(sha256(convert_to(pc,'UTF8')),'hex'),
    android_room=false,android_hash=null,setup_hash=null,setup_until=null,
    guest_hash=null,ticket_hash=null,expires=null,body='',rev=0;
  if public.camp_duo('setup',other,setup)->>'error' is distinct from 'denied'
    or public.camp_duo('invite',device,invite)->>'error' is distinct from 'denied'
    then raise exception 'Unprovisioned access'; end if;
  perform public.camp_duo('setup',pc,setup);
  update duo_private.cabin set setup_until=now()-interval '1 minute';
  if public.camp_duo('activate',device,setup)->>'error' is distinct from 'denied'
    then raise exception 'Expired setup accepted'; end if;
  perform public.camp_duo('setup',pc,setup);
  if public.camp_duo('activate',device,setup)->>'rev' is distinct from '0'
    or public.camp_duo('activate',device,setup)->>'rev' is distinct from '0'
    or public.camp_duo('activate',other,setup)->>'error' is distinct from 'denied'
    then raise exception 'Setup retry or reuse'; end if;
  perform public.camp_duo('invite',device,invite);
  if public.camp_duo('invite',pc,setup)->>'error' is distinct from 'busy'
    or public.camp_duo('read',pc)->>'error' is distinct from 'denied'
    then raise exception 'Host overlap'; end if;
  r := public.camp_duo('join',guest,invite);
  if r->>'paired' is distinct from 'true'
    or public.camp_duo('join',other,invite)->>'error' is distinct from 'denied'
    or public.camp_pocket('status',pc)->>'error' is distinct from 'denied'
    or public.camp_duo('setup',pc,setup)->>'error' is distinct from 'busy'
    then raise exception 'Exclusive pairing'; end if;
  -- Only a PC with its protected owner key can claim the Android host's link.
  perform public.camp_pocket('issue',device,setup,-1,'MH2.'||repeat('x',80));
  if public.camp_pocket('claim',other,setup)->>'error' is distinct from 'denied'
    or public.camp_pocket('claim_pc',guest,setup,-1,other)->>'error' is distinct from 'denied'
    or public.camp_pocket('claim_pc',pc,invite,-1,other)->>'error' is distinct from 'denied'
    or public.camp_pocket('claim_pc',pc,setup,-1,encode(sha256(convert_to(other,'UTF8')),'hex'))->>'box'
       is distinct from 'MH2.'||repeat('x',80)
    then raise exception 'PC claim authorization'; end if;
  perform public.camp_pocket('ack',other);
  if public.camp_pocket('claim_pc',pc,setup,-1,encode(sha256(convert_to(other,'UTF8')),'hex'))->>'error' is distinct from 'denied'
    or public.camp_pocket('read',other)->>'paired' is distinct from 'true'
    or public.camp_pocket('read',pc)->>'error' is distinct from 'denied'
    then raise exception 'PC link reuse'; end if;
  perform public.camp_pocket('revoke',device);
  if public.camp_pocket('read',other)->>'error' is distinct from 'denied'
    or public.camp_duo('read',guest)->>'paired' is distinct from 'true'
    then raise exception 'Unlink should remove only the linked PC'; end if;
  perform public.camp_duo('close',device,'',(r->>'rev')::bigint);
  perform public.camp_duo('invite',pc,invite);
  if public.camp_duo('join',guest,invite)->>'paired' is distinct from 'true'
    or public.camp_duo('read',device)->>'error' is distinct from 'denied'
    or public.camp_pocket('status',pc)->>'linked' is distinct from 'false'
    then raise exception 'PC hosting regression'; end if;
  raise exception using errcode='Z0001',message='Roll back test data';
 exception when sqlstate 'Z0001' then null;
 end;
end $test$;
