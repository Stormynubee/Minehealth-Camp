# Pair devices and move Miso

[Overview](../../README.md) · [Build Camp](BUILD.md) · [Privacy](../../SECURITY.md)

Camp starts in local-only mode. The repository has no preconfigured account. Choose one connection method on both devices. Before pairing, use the gear menu to save an encrypted backup on each device. Keep both passwords safe.

## Private Wi-Fi

1. Connect the Windows PC and Android phone to the same trusted network.
2. On Windows open **Gear → Host on my private Wi-Fi → Save connection**. Select **Show connection details**.
3. On Android choose **Pair with my PC**. Enter one displayed private IPv4 address without a port and the 32-character key. Save the connection.
4. Create a sample quest on each device. Choose **Sync now** and check both lists. A second exchange may be necessary because the PC returns its last saved snapshot while merging a new request.

The PC listens on TCP 48763 while hosting. Guest Wi-Fi can block device-to-device traffic. Keep the port private. To stop hosting choose **Local only** and save. Android can keep recording changes while Windows is off.

## Boss Trail

Install the sync update on both devices. It picks up a previous local fight automatically. Pair using personal sync, which merges other personal Camp records too. Together rooms do not carry your battle.

On private Wi-Fi, leave Windows running and open Boss Trail on both devices. After pairing, moves and answers sync automatically. Check that the same turn, question and HP appear before switching. Windows hosts the save. The phone checks for changes about every two seconds while Boss Trail is visible, less often for large saves or connection failures. It retries automatically when you return to the app or reconnect. No manual refresh is needed. **Save & leave** preserves the fight. **End battle** closes it on both devices once synced.

The encrypted snapshot includes the question, shuffled choices, selected move, answer feedback, hearts, power, combo and boss HP. If both devices edit a fight offline, the later turn wins. An answered turn takes precedence over an unanswered copy. Conflicting answers share one attempt ID and resolve by timestamp and record ID. Only one fight can be active. Starting separate fights offline can replace one of them when the devices reconnect.

## Miso’s travel log

```mermaid
sequenceDiagram
    participant PC as Windows
    participant S as Sync
    participant A as Android
    PC->>S: Send journey to phone
    Note over PC: Hide the floating cat
    S->>A: Deliver journey on next sync
    A->>S: Acknowledge the trip ID
    S->>PC: Confirm arrival
    A->>S: Send a new journey to PC
    S->>PC: Restore the desktop cat
```

In a fresh pair Miso starts on the PC. Select **More → Miso’s den → Send to phone**. Open Android Camp for delivery. The other device can also use **Call Miso here**, which asks the current owner to start the trip. Keep the receiving app open until the handoff finishes.

Each journey has a sequence number, a destination and an ID. A receipt names the trip it acknowledges. The receiving side ignores older journeys. A call refers to the journey visible when it was made. This prevents an old call from replaying after a later trip.

The pet lives in the Android app. The optional Windows companion reads a local location marker. The travel protocol does not transfer desktop coach chat or its API key.

## Boss Trail internet edition

### Pair by QR

**One QR for Device sync and Room** is available in web build 20 or later on both devices. On the Windows host of an existing paired Room, open **Device sync → Show pairing QR → Device sync + Room**, or start in **Room → My phone → Pair both with one QR**. Use this only on your own phone. On Android, choose **Scan PC code** in Device sync or **Scan room QR** in Room, leave Room selected and tap **Pair devices**. Look for **Phone linked to Room** above Quick access and **Minehealth cloud connected** under Device sync. If a connection drops, use **Retry Room link** in the same dialog. A previously linked Room stays in place. Older Android clients can redeem only the personal sync portion, so update both devices first.

The one-time encrypted envelope carries the host’s temporary phone invitation alongside the personal sync code. It contains no Room history. The QR lasts two minutes. The Room invitation inside it expires ten minutes after creation. Generating another combined QR replaces the unused invitation. For separate permissions choose **Device sync only** or **Room → My phone → Create phone code**. Unlinking a phone in Room leaves personal sync unchanged.

In the configured QR builds, open **Sync and backups → Show pairing QR** on Windows. If prompted, choose **Connect & show QR** to use the private code saved on the original PC. Point your normal Android camera at the QR and tap the link. If a browser opens, tap **Open Minehealth**. Unlock Camp if prompted, then choose **Pair devices**. Only scan your own PC. If your camera does not recognize the link, use **Sync and backups → Scan PC code** inside Minehealth. That scanner also accepts the old QR format.

If Windows reports **Code rejected**, choose **Show pairing QR**. When the original PC has a working saved code, select **Use saved code & show QR** to restore personal sync and merge your records. Cancel leaves the previous connection unchanged. If no working code is available, enter your own personal sync code or use private Wi-Fi. A Room invitation or phone link belongs in Room. It cannot connect your personal records.

The [public pairing page](https://minehealth-pair.nearbyaccordion128.chatgpt.site/) uses the URL fragment for the one-time key and removes it from the browser address bar. The Android App Link targets the signed Boss Trail package. For a separate deployment, copy the contents of `camp/pairing`, including `.well-known`, and add `camp/web/panorama.png` as `valley.png` and `camp/web/cat0.png` as `miso.png`. Use the matching hostname, application ID and signing fingerprint in the client, manifest and association file.

Each QR is private and can be redeemed once within two minutes. Generating a replacement invalidates the previous QR. Anyone who redeems it gets continuing access to personal sync and can also access Room messages if you selected the combined option. Hiding the code cannot revoke a completed pairing. Keep the private code and any QR screenshots out of messages and public posts.

For a separate deployment of the dedicated Boss Trail relay, apply [phone_qr.sql](../../camp/server/phone_qr.sql) after creating the dedicated sync table. This adds one slot for an encrypted pairing envelope and checks the issuer against the existing sync policy. The original PC can load its saved code from `%LOCALAPPDATA%\MinehealthCamp\Internet-pairing-code.txt`. If unavailable, configure internet sync manually once on Windows.

### Manual pairing

Configured personal builds offer **Sync and backups → Internet sync (Supabase)**. Back up both devices, then enter the same private internet pairing code on each and save. Wait for the first device to show **Minehealth cloud connected** before connecting the second. This replaces the previous Wi-Fi connection mode. The existing Wi-Fi key and Together codes do not grant cloud access.

The relay stores one encrypted personal snapshot, including the active battle, health logs, tasks and encrypted journal entries. Neither device needs to stay online after its changes reach the relay. Keep the sending app open until it connects, and check the turn on the receiving device. Offline edits merge after reconnection. Choosing **Local only** stops future sync on that device and leaves the existing cloud copy in place.

The public checkout keeps cloud settings blank. A private build can use a separate table by setting the optional cloud configuration field `table` to `camp_boss_sync` in both staged clients. Provision it with a separate policy digest using the Supabase template with `camp_sync` renamed to `camp_boss_sync` and `camp_next_revision` renamed to `camp_boss_next_revision`. Apply private settings after preparing the Android compatibility directory and before bundling. Never bundle the private pairing code.

## Optional Supabase relay

Use a separate project under your control. No shared server credentials are included.

1. On a trusted computer generate a random 32-character hex pairing code and its policy digest with the local script below. Do this privately, outside CI.
2. In a local copy of [supabase.sql](../../camp/server/supabase.sql), replace every `__PAIR_DIGEST__` with the **policy digest only**. Run it once against the new project. Do not store the pairing code in SQL or Git.
3. Put the project’s HTTPS URL and **publishable** key in a local copy of [cloud.json](../../camp/src/cloud.json). Never use a secret or service-role key. Rebuild both clients. The Supabase option appears when these settings are present.
4. Choose **Supabase** on each device, enter the same pairing code, save and test with sample records.

```python
from hashlib import sha256
from secrets import token_hex

code = token_hex(16)
access = sha256(("camp-cloud-access:" + code).encode()).hexdigest()
print("Private pairing code", code)
print("Policy digest", sha256(access.encode()).hexdigest())
```

The client sends a derived access header. Row-level policies compare its digest. The relay stores one encrypted envelope with a revision. The app reads that revision before fetching the body and includes the prior revision in each update. A conflicting write triggers another merge. This design is for one trusted pair per project.

## Together

Together connects an Android host to an invited Windows PC, or two Windows PCs with an optional linked Android phone. The self-hosted personal sync relay does not provide rooms. Community builds start with both cloud endpoints blank. In a configured Boss Trail release both PCs use the same Windows app. The PC with the protected owner profile creates an invite and the other joins. The relay checks the owner credential and accepts only one guest. Do not copy the host profile to a guest PC.

1. Use a fresh Supabase test project. On the Windows host, run `pwsh -NoProfile -File ./windows/setup-room.ps1` from the camp directory with PowerShell 7.2 or newer. The script stores a separate Windows-protected owner profile and prints only the policy digest. Repeating the command reuses that profile.
2. In a private copy of [together.sql](../../camp/server/together.sql), replace `__DUO_OWNER_DIGEST__` with the printed digest. Apply that file once, then apply [pocket.sql](../../camp/server/pocket.sql) followed by [android_host.sql](../../camp/server/android_host.sql) and [room_devices.sql](../../camp/server/room_devices.sql) once each. Test with [android_host.sql checks](../../camp/tests/android_host.sql), which roll back their fixtures. Keep the original templates unchanged.
3. For a self-hosted build, set the project URL and publishable key in a local copy of [duoConfig.json](../../camp/src/duoConfig.json). Leave `guestOnly` false to support both PCs, or use true for a dedicated guest build. Rebuild the web client before packaging. Keep configured builds and edits out of source commits.
4. Open **Room** on the host and create an invite. Send the DUO code privately. The other person has 15 minutes to join. Each person chooses whether to share distraction alerts during a focus round. **Stop partner alerts** leaves local reminders on.
5. To link your own phone, open **Room → My phone** on the host. Enter the one-time phone code in Room on Android within ten minutes. Unlinking the phone leaves the two PCs connected.

### Partner status and emotes

Open **Room → Set status** to choose a preset or enter up to 60 characters. The default is two hours. Choose 30 minutes, one hour, four hours or until cleared if that works better. In Windows Moonrise, click the status below the title to write your own, set an expiry or clear it. On Android, tap the profile button. A guest whose typing is paused can still use presets or clear a status.

Each side has one status. A linked device shares its host’s status. A later timestamp wins when a phone reconnects, so keep device clocks synchronized. Expiry hides the label locally, including while offline. The last value can remain in the encrypted room until cleared or replaced. Status updates never open chat history, light the message star or automatically broadcast what the coach detects.

In Moonrise’s emoji picker, open **Packs** on Windows or the collection list on Android. The ten supplied archives appear as seven collections with static and animated artwork together. Search across collections by emote name. In a message, type `:PepeClap:` or `/rooSips` as a separate word. Names ignore capitalization. Type `/` or `:` to browse all 349 emotes. Any part of a name works. Exact names appear first, followed by names starting with those letters, then names containing them elsewhere. Scroll and tap a match, or use ↑ and ↓ to start keyboard selection, then any arrow key to navigate. Enter inserts the selected emote. Tab inserts the selection or the first match. Escape dismisses suggestions. Select an emote, optionally add text, then send. Miso previews loops on hover. Each message renders up to six emotes, with additional names shown as text. The encrypted conversation carries short names. Updated native apps supply the artwork locally. Older versions may display the names.

### Room admin panel

On the PC or Android phone that issued the invite, open **Room → Admin panel**. The device list shows membership by role. A paired room has one guest PC and at most one extra device on the host side. Use **Refresh devices** to recheck that link. The list does not track who is online or identify people sharing a device.

- **Block typing** pauses new guest messages, replies, photos, GIFs and typing signals in Moonrise after the guest syncs. Existing drafts stay in the open chat. The guest can use the local History shortcut field. Reactions, Meow, Moonpeek controls, study tools and the ability to leave remain available.
- **Allow typing** restores the composer. Messages queued before the guest received the pause are held locally and send automatically after sync resumes. A send committed before the pause can still arrive.
- **Remove linked device** revokes the extra device’s room credential. Personal sync is separate. **Remove partner** closes this two-person room, revokes the guest and linked device, clears shared server data and ends access to that room’s history. A new invitation starts a fresh room. Neither operation remotely wipes offline copies. Both require confirmation.

Use Camp and Miso 3.7.49 with web build 37 or later on all devices. Admin actions require an online host credential check. The pause is a preference inside the encrypted room and is enforced by updated clients. An older or modified client can ignore it. Use removal to revoke server access. The existing Disconnect action remains available to either participant.

### Moonrise on a linked phone

After linking in Room, open **Settings → Quick access**, type `cookie` and tap the arrow. Personal Device sync alone cannot grant access. Use the bell to turn on a silent star notification and allow notifications in Android settings. The gear star stays until you open Moonrise on that phone. Delivery can pause while Android suspends the app. Open Camp to catch up. A recent private meow can play while Moonrise is open.

Press Back, the close arrow, Escape or the apostrophe to clear the view and the unsent draft. To view retained messages again, enter 🍪🍪 in Quick access or in the empty composer. The pair of cookies is consumed locally. An ordinary reopening shows messages received since the last dismissal. These controls do not delete the encrypted room history. Both opening methods share an opening notice with the other side.

### Send hearts or flowers

In Moonrise, select **Hearts** or **Flowers** next to **Moonpeek** on Windows or **Meow** on Android. Hearts rise with golden sparks. Flowers open in a wave and scatter petals. These buttons send immediately and leave the draft and attachment intact. The emoji picker and message reactions remain available.

Update both devices to 3.7.59 with web build 47 or later. Keep Miso running on Windows or Camp in the foreground on Android. The effect can appear with chat closed. It covers the active Windows display or the Camp screen, allows clicks through and clears within six seconds. Reduced motion uses a short still arrangement. Leave six seconds between sends.

Room carries the effect privately and keeps no chat entry. A send confirmation means the app accepted the effect. It cannot confirm that someone saw it. Invitations expire after 14 seconds. Mute Miso alerts to skip effects. Active shared focus and the breathing screen also suppress them. Blocking guest typing prevents new guest effects.

Miso 3.7.61 on Windows reuses the same artwork throughout a shower and updates positions with the display. The count, timing and reduced motion option are unchanged. To compare Windows builds, run `camp/tests/gift_render.ps1 -Exe <path-to-Miso>` in a fresh Windows PowerShell process for each executable. This times software rendering at 1920 by 1080, including 168 pieces during the busiest part of a shower.

### Take a minute together

In Moonrise, type or paste `/breathe` on its own and press **Enter** or **Send**. Leave Miso running on Windows or keep Camp in the foreground on a linked Android phone. Both people need the update (3.7.58 with web build 46 or newer) and a connected Room. The invitation fills the active Windows display or the foreground Android app, even with chat closed. During Moonpeek, Windows reserves room for the sharing controls. An untouched incoming invitation closes after a minute. The two screens use the same start time, so a device that takes a few seconds to connect joins partway through. Keep device clocks set automatically.

The minute runs automatically on both screens. Follow the moon for two breaths if comfortable (four seconds in, six out, no hold). At 20 seconds, look for a color. At 30, relax your jaw. At 40, take space before replying. At 50, consider one manageable next step. Breathe at your own pace throughout. Reduced motion keeps the scene still.

Use **Try grounding instead** to skip breathing or **Stay here** to explore the current exercise at your own pace. The sparkle button opens **More exercises**. Pick a path or **Return to the timed pause**. The shared clock keeps going while you explore. **Replay solo** starts a new minute on this device only.

Both screens start at 28% app volume with river, then rain, then forest [field recordings](../../camp/web/AMBIENCE.md), changing every 20 seconds. Tap the sound button to change volume, keep one recording or choose **Silence** for this pause and its replays. These choices stay local. Automatic playback stops at the end or when you close. Device volume still applies. If autoplay is blocked, tap **Play**. A [review of nature sounds](https://doi.org/10.1073/pnas.2013097118) found average reductions in stress and annoyance. Individual preferences vary.

**Close**, Escape or Android Back ends only your view. After a minute, **Replay solo** gives you more time. An incoming invitation also has **Mute invites for 1h** for that device. None of these choices sends a response.

The command leaves replies and attachments in place. It creates no chat message, history entry or unread star. The encrypted Room carries a live invitation and a fallback marker with an ID, side and start time. Devices ignore invitations after 18 seconds and discard old markers on a subsequent write. Quick repeats and offline starts give a local minute. Muting Miso alerts silences incoming invitations. Guests cannot send invitations while their messages are paused. A shared pause means an invitation was sent or queued, without confirming that anyone opened it.

The guidance draws on [NHS breathing exercises](https://www.nhs.uk/mental-health/self-help/guides-tools-and-activities/breathing-exercises-for-stress/), [taking time out during conflict](https://www.nhs.uk/every-mind-matters/lifes-challenges/maintaining-healthy-relationships-and-mental-wellbeing/), [Oxford Health grounding exercises](https://www.oxfordhealth.nhs.uk/camhs/self-care/sleep/relaxation/ground-yourself/) and [YoungMinds on exam stress](https://www.youngminds.org.uk/young-person/coping-with-life/exam-stress/). The one-minute format and timing are app design choices. These optional exercises are general coping tools.

### Sharing websites in Moonrise

Paste an `https://`, `http://` or `www.` address into a chat message. Every recognized link opens in your regular browser. The first link also gets a clickable preview card. You can still reply to the message or react from its message actions.

When you send a public HTTPS link, your app tries to read the website’s title and description. If the site requires a login, redirects, or doesn’t provide metadata, the card shows the address. The preview travels with the encrypted message. Receiving the message or opening saved history doesn’t contact the website.

### Saved Moonrise history

Update Camp and Miso on each PC and Camp on Android. In the conversation, enter 🍪🍪 by itself. Spaces and emoji presentation marks are fine. The history controls appear above the conversation. Starting in 3.7.48, the ordinary conversation and cookie shortcut only show messages sent from the fixed cutoff onward. The earlier archive has a separate shortcut. It opens only earlier messages. Closing, returning to Latest, sending a message, or minimizing that archive on Windows hides it again. The division uses the sender’s timestamp, including for delayed messages. Updating later does not move the cutoff. **Older** loads a page of messages, **Newer** moves back toward the present and **Latest** returns to live chat. Windows search covers the current page. You can reply from a saved page. New reactions apply to live messages.

The encrypted room carries up to 60 recent messages, fewer with photos. Each updated device saves the existing conversation it can still read and the messages it syncs from then on. Saved messages have no count or time cutoff. Only available device storage limits how much you can keep. A storage warning means you should free space and let the app retry. Keep the app data intact.

If you missed messages, leave the updated apps open and connected in the same Room. Use **Sync history** on the device missing messages. It asks the other linked devices for missing entries, including attachments. Large transfers take time. Afterward, return to **Latest** and choose **Older** again. Repeat on another device if it has gaps. This can only restore messages that still exist somewhere. The archive is separate from personal backups. Clearing app storage, uninstalling, or losing access to the original room can make history unavailable.

### Hosting from Android

For direct hosting, on the provisioned Windows PC choose **Room → Set up Android host**. On Android enter this private HOST code under **Room → Enable hosting** within 24 hours. A new code invalidates any unused code. Activating it replaces the previous Android host. Android keeps a separate device credential on the phone, outside personal sync and backups.

Now you can leave the original PC off and select **Room → Create invite** on Android. Give the DUO code only to the invited PC. The existing PHONE code is for linking to a two-PC session. Only one device can host the room at a time. To use your other device without closing the room, leave the original host in place and link the other device.

With build 7 your partner can copy the DUO code and select **Room → Paste & join**. For manual entry, paste and press Enter. Private device codes are rejected. The phone scanner in Room accepts room codes only. The scanner in Sync is for personal records.

To add your PC to a room hosted on Android, select **Room → Join my phone’s room** on the provisioned PC. On Android tap **My PC → Scan room QR → Allow my PC**. Click **Finish linking** on Windows within ten minutes. If camera permission is unavailable, use **Show manual code** on Windows and paste that DESK code on your phone. The relay requires the PC’s protected owner credential and the phone’s confirmation. It issues access to a separate device credential for this room. Unlinking removes this access without closing the room.

Disconnecting a room clears shared content for both people once online. Use a test room to try this. Personal sync has its own settings and credentials.

## Optional self-hosted relay

The [server directory](../../camp/server) contains a single-household Python relay with SQLite and a Caddy HTTPS proxy. On a host you maintain, point a domain at the host and set `CAMP_DOMAIN` and `CAMP_TOKEN` through private environment settings. Use a random URL-safe token of at least 32 characters. Start Docker Compose from that directory with `docker compose up -d --build`. Back up the persistent volumes and limit requests at the gateway.

On both devices choose **Private HTTPS server**. Enter the HTTPS origin, server token and a different encryption password of at least 16 characters. The relay accepts GET and conditional PUT at `/v1/camp`.

## Recovery and limits

- Android sync runs while the app is open. A remote alarm edit must reach Android before it can ring there. Local alarms remain independent.
- Ordinary record conflicts use timestamps and a record ID tie-breaker. Keep device clocks accurate. Simultaneous edits to one record can overwrite one another.
- The snapshot limit is 12 MiB, including encoding. Large photo collections can exceed it. Keep a separate backup.
- For a stuck trip, reopen both apps, confirm the same connection method and run a manual sync. If the sender closed before uploading, the recipient must wait for it to reopen.

## Moonpeek study sessions

Use Camp and Miso 3.7.45 with web build 34 or newer on both Windows PCs. Update linked phones too. Keep both PC clocks synchronized and check that you are in the intended Moonrise room.

1. Each person opens Moonrise and clicks **Moonpeek** beside **Meow**. Hide private information. Click **Choose screen & join** and approve a study window or screen in the system picker. Each PC chooses once per session. Cancel leaves sharing off.
2. Keep the small top bar visible. **Waiting** means the other person has up to 30 minutes to join. When the photo count appears, either person can click **Moonpeek** in chat to request one photo of the other person’s selected surface. No further preview or approval appears for individual pictures. Each side can request one every 15 seconds.
3. The sharing PC shows a receipt in the bar. The photo appears as **Moonpeek · Shared screen** from that PC in both chats, including linked phones. There is no extra star or sound on updated clients. Phones can view photos only. The count reflects pictures queued locally. Delivery depends on room sync.
4. Use **Stop** on either PC to end sharing. Closing Moonrise, locking Windows or quitting Miso stops local sharing. Minimizing chat to the pet leaves sharing active with the bar visible. Once both people join, sharing has no time limit while the PCs stay connected. After sharing ends, both people must join again.

The selected surface is live locally throughout the session. Only requested stills enter chat. A covered indicator or Stop target blocks capture. Requests expire after five seconds. Loss of the live connection or missing heartbeats ends the session, with up to nine seconds for a peer timeout plus polling time. If a session ends unexpectedly, check that both PCs are online, keep the bar uncovered and rejoin on both sides.

Closing chat hides earlier rows locally. Type 🍪🍪 into an empty composer to see retained history. Moonpeek photos follow the same [saved history rules](#saved-moonrise-history) as other attachments. Stop cannot retract a photo already queued, delivered or saved.

## Moonrise calls

Update both devices and open the paired Moonrise chat. Choose the handset for voice or the camera for video. The caller grants device access first. An incoming ring opens a separate call screen with Answer and Decline. Answering a video call requests camera and microphone access. Voice uses only the microphone. The first device to answer connects.

During a video call, click or tap the small preview to make that person the main view. Tap your enlarged video or the partner preview to return. Tap the large partner video in the original layout to hide your preview and fill the window. This can crop the edges. Tap again to fit the full picture. Drag the preview to move it. **Restore layout** resets the view and returns the preview to the lower right. Layout changes affect only your screen.

Open **Devices** in the call header (the sliders icon on small screens) to change the microphone or, during video calls, the camera. The menu lists inputs exposed by the device after permission is granted. Switching microphones preserves mute and deafen. Choosing a camera while video is off selects it for the next time you turn video on. Choices last for this call and stay on your device.

Mute silences your microphone. Deafen silences both directions and restores your previous mute choice when turned off. Cam off stops the local camera track. End disconnects and releases the devices. The header shows the connection type, estimated round trip in milliseconds and elapsed time. The estimate excludes capture, playback and buffering delays.

- Windows requires Miso and WebView2. Minimize the call window to keep talking after closing chat or Camp. Closing the call window or quitting Miso ends the call.
- Android requires Camp in the foreground to receive a ring. Minimize the call and use Return to call, or press Home and use the ongoing call notification. Camera or audio may pause under Android background restrictions. Removing the task, force-stopping or killing Camp can end the call. No push wake-up is sent to an app that has exited.
- Call setup uses encrypted, temporary Room broadcasts. WebRTC carries encrypted audio and video outside the message database. Direct connections can reveal network addresses to your partner. Google and Cloudflare STUN services see the connecting network address. No recording or call history is created by Camp.
- Both endpoints need a working network. Direct calls can fail on restrictive Wi-Fi, VPNs or carrier networks. Try a different network if the call cannot connect.

### Optional TURN relay

The default build uses direct WebRTC. For deployment behind restrictive NATs, deploy [moonrise-turn](../../camp/server/functions/moonrise-turn/index.ts) to the Room Supabase project with JWT verification disabled for that function only. It verifies the existing Room credential through the read RPC before requesting four-hour Cloudflare TURN credentials. Set TURN_KEY_ID and TURN_API_TOKEN only in Edge Function secrets. Configure provider quotas and rate limits before enabling relay use. The in-memory burst guard applies to a single function instance. Add the boolean turnEnabled to the public build configuration and rebuild both clients. Keep provider credentials out of public configuration. A broker timeout falls back to direct ICE.

See [WebRTC peer connections](https://webrtc.org/getting-started/peer-connections), [Cloudflare TURN credentials](https://developers.cloudflare.com/realtime/turn/generate-credentials/) and [Android foreground services](https://developer.android.com/develop/background-work/services/fgs/service-types). Run tests/calls.py from camp after building. Set CALL_TEST_TURN=1 for the forced relay test with an isolated loopback coturn fixture on port 34790 using the test credentials in the script.
