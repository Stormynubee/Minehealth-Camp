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

The desktop bridge exchanges timers, tree progress and short-lived commands. Foreground checks are opt-in. A title match can include a study video. Partner alerts need separate permission and omit titles, app names and URLs. Turn off the older Focus watch separately. A partner can see and edit shared tasks and notes and can disconnect the room.

Emotes include a preset ID, coat number and Morse caption inside the encrypted note history. Previewing an emote does not send it. A linked phone can also view the history.

Moonrise messages, replies and photos use a separate history inside the encrypted room. Each message body is encrypted in the local queue and cache using AES-GCM with a room-derived key. The client migrates existing 3.7.24 chat items on successful sync. Update all linked devices. Old builds and offline copies may still show previous messages until updated. Ordinary Morse notes remain readable in Room.

The visible star can signal an unread message to anyone looking at the desktop. Camp passes the latest incoming message ID to Miso in the background without opening the message body. Miso keeps that random ID and an unread flag in local settings. Opening Moonrise clears the flag on this PC without sending a read receipt.

The shortcut is a convenience for screen privacy. Anyone with the shortcut can open the window on an unlocked, paired PC. Local software running as the user and devices holding the room secret are inside the trust boundary. The keyboard shortcut matcher tracks prefix length in memory and does not log keystrokes. Focused applications can still receive those keys. Custom shortcuts are protected with Windows DPAPI for the current account. The dismiss shortcut clears the local view and draft. It cannot recall sent or queued content, clear another application's input or prevent screenshots.

Keep the Windows room owner profile, phone code and personal sync code private. Send a partner only the temporary DUO invite. Revoke a linked phone if you lose access to it.

## Deployment boundaries

The sample has no provisioned cloud account. Never bundle a Supabase service-role key, signing material or a live pairing code. Use a separate test project for development. Redact authorization headers and payloads in proxy logs. Do not forward the private Wi-Fi port to the internet.

The original web service has its own accounts and storage. The Camp notes above do not describe that service. This is a personal tracking tool. Test alerts on the actual device and keep an independent reminder for anything essential.
