# Security and privacy

## Reporting a problem

Use private vulnerability reporting under the repository’s Security tab if available. Otherwise contact the maintainer privately through an established channel. Do not post real health records, backup files, journal entries, pairing codes, access headers or tokens in an issue. Include the affected version, the impact and a minimal example using fictional data.

## What Camp stores

- Local-only mode keeps app records in the current WebView or browser profile. **Ordinary local records are not individually encrypted.** Use a protected device account and screen lock.
- The optional journal encrypts entries and photos using its own password. There is no password reset. Pair first if creating a journal across two devices.
- Backup and sync use encrypted snapshots. Personal timer state can sync between paired devices. Connection settings stay on each device. A snapshot still contains encrypted journal entries. Keep the journal password, backup password and device pairing secret separate.
- Sync credentials are accessible to the running client. Treat access to the local app profile as sensitive. The desktop coach stores its optional key using Windows account protection. Sending a question through AI chat can send that question and study context to the configured provider.
- The travel marker contains only `pc`, `phone` or `travel`. Focus monitoring is disabled by default in the repository build. If enabled, the companion can inspect foreground applications for reminders.

## Focus reminders and Together

The Windows focus coach has a separate opt-in on each PC. During the chosen hours Miso samples the foreground process and supported browser titles locally every three seconds to estimate per-app time. Full-screen YouTube can count without keyboard or mouse activity. Classification uses keywords and can be wrong. Miso discards titles after classification and keeps counters, a page identifier for corrections and short goals in memory. Saved app exceptions and limits stay in local preferences. No screenshots, raw titles, app names, URLs or message text go to the provider or a paired device through this feature.

The Windows app’s local timer connection includes study-page and quiet flags, the end of an active imported study block and a recent local attempt timestamp for up to five minutes of live updates. The last local frame can remain on disk after exit. The companion ignores stale frames. This connection excludes questions, scores and answers.

The **Study one question** shortcut sends a local practice command through the existing timer connection. It carries no foreground activity or selected obstacle. The unfinished set and launch preference use device-local storage, excluded from personal sync and backups. Submitted answers use the existing Boards history, including a result such as guided or missed. These records can sync to your own paired devices. They stay out of Room. The question picker, hints, examples and early soft-limit check work without AI.

A rapid return can send a broad category and restart type to Command Code under the existing AI opt-in and 30-minute question budget. The only supported decisions are recall, example and paper. These change the offered practice action. The user opens it. Other optional AI check-ins send a broad activity category and whether the limit was reached, or a preset difficulty and suggested duration, through the configured Command Code account. A scheduled question can use credits once per 30 minutes. Choosing a goal can trigger one additional request per five minutes. Preview works offline. Turning off AI stops new requests. Requests already sent can still be billed. Existing Forest and partner alert settings are separate.

The desktop bridge exchanges timers, tree progress and short-lived commands. Foreground checks are opt-in. A title match can include a study video. Partner alerts need separate permission and omit titles, app names and URLs. Turn off the older Focus watch separately. A partner can see and edit shared tasks and notes and can disconnect the room.

Emotes include a preset ID, coat number and Morse caption inside the encrypted note history. Previewing an emote does not send it. A linked phone can also view the history.

Moonrise messages, replies, GIFs and photos use a separate history inside the encrypted room. Each message body is encrypted in the local queue and cache using AES-GCM with a room-derived key. The client migrates existing 3.7.24 chat items on successful sync. Update all linked devices. Old builds and offline copies may still show previous messages until updated. Room’s scratchpad uses local storage on this device and is excluded from sync and backups. Previous shared Morse notes remain in the encrypted room history for compatibility with older clients. They are hidden from the current Notes view.

Moonpeek is a separate, optional Windows sharing session. Each person grants display access locally through WebView2. Once both people join, the selected surface stays live locally with a visible Stop bar and no fixed end time. Either person can stop sharing. Locking Windows or losing the room connection ends the session. Sharing never resumes automatically. A request during the joint session can post a still image without a second confirmation. Audio is disabled. Session identifiers, readiness and requests travel as encrypted, short-lived room signals. The room key is shared, so these signals do not prove the identity of a person or a particular device. Only join a trusted room. Photos go through the normal encrypted Moonrise queue and can appear on every linked device. Stop blocks new captures and cannot recall queued or delivered photos. [Session controls and limits](docs/camp/SYNC.md#moonpeek-study-sessions)

Windows and Android clients send encrypted typing, stop and sync hints through Supabase Realtime on a topic derived from the room secret. The relay sees connection and timing metadata. Draft contents stay local. Typing expires after 4.5 seconds without another signal. Messages still use the versioned room service. The chat client reuses decrypted messages in memory while the conversation is open and drops that cache on dismissal, room changes or inactivity. GIFs use local files or bundled cat loops.

When Camp exits, Miso can run the room client in a background WebView2 controller with the same Windows profile. Camp and Miso serialize ownership of that profile. A Camp password blocks standalone access unless the user explicitly permits it from the unlocked Room screen. That permission allows anyone using the same Windows session to access Room through Miso after Camp exits. Changing the password clears it.

The visible star can signal an unread message to anyone looking at the desktop. Camp passes the latest incoming message ID to Miso in the background without opening the message body. Miso keeps that random ID and an unread flag in local settings. Opening Moonrise clears the flag on this PC. Opening via shortcut also shares the latest opening time inside the encrypted room. This is visible to the other side as a system notice. No shortcut characters or per-message read receipts are sent. Reaction choices and opening times are stored as room metadata in the local cache. Minimize keeps the draft in memory.

From 3.7.47 each linked device retains synchronized Moonrise messages in a separate IndexedDB archive until app data is removed. Message bodies, replies and attachments stay sealed. The local index contains a room digest, message IDs, sender sides, timestamps, reactions and photo markers. Personal backups exclude the archive. Any device linked to the current room can request older messages from connected devices through the authenticated room exchange. Linking another device can therefore grant access to the full conversation. Disconnecting does not erase existing copies.

Closing Moonrise clears the conversation view and draft on that device. A local list of message IDs keeps previously displayed rows hidden on the next normal opening. From 3.7.48, the cookie gesture shows only the recent period. The earlier archive uses a separate local gesture. Neither gesture changes the room encryption key or erases messages. Anyone with the gesture and access to the unlocked app can use it. A linked device running an older build may still display all its saved messages. Update every device. Closing does not erase the encrypted queue, revoke any device or delete another device’s copy.

On Android, Quick access requires the existing Room authorization. A linked phone keeps its own read marker and shows a star on the settings gear. The optional system notification contains the app name and a star. Android notification access and background execution limits apply. No remote push token is registered. The Android window requests secure display while Moonrise is open. Device keyboards and notification history are controlled by the operating system.

The shortcut is a convenience for screen privacy. Anyone with the shortcut can open the window on an unlocked, paired PC. Local software running as the user and devices holding the room secret are inside the trust boundary. The keyboard shortcut matcher runs separately from window rendering, tracks prefix length in memory and does not log keystrokes. Miso Settings also accepts the same shortcut locally in a masked Quick access field. It clears the field on submission or when hidden. Both routes use the current shortcut and the same room authorization. Focused applications can still receive those keys. Custom shortcuts are protected with Windows DPAPI for the current account. The dismiss shortcut clears the local view and draft. It cannot recall sent or queued content, clear another application's input or prevent screenshots.

Keep the Windows room owner profile, phone code and personal sync code private. Send a partner only the temporary DUO invite. Revoke a linked phone if you lose access to it.

## Deployment boundaries

The sample has no provisioned cloud account. Never bundle a Supabase service-role key, signing material or a live pairing code. Use a separate test project for development. Redact authorization headers and payloads in proxy logs. Do not forward the private Wi-Fi port to the internet.

The original web service has its own accounts and storage. The Camp notes above do not describe that service. This is a personal tracking tool. Test alerts on the actual device and keep an independent reminder for anything essential.
