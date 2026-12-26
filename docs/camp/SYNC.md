# Pair devices and move Miso

[Overview](../../README.md) · [Build Camp](BUILD.md) · [Privacy](../../SECURITY.md)

Camp starts in local-only mode. The repository has no preconfigured account. Choose one connection method on both devices. Before pairing, use the gear menu to save an encrypted backup on each device. Keep both passwords safe.

## Private Wi-Fi

1. Connect the Windows PC and Android phone to the same trusted network.
2. On Windows open **Gear → Host on my private Wi-Fi → Save connection**. Select **Show connection details**.
3. On Android choose **Pair with my PC**. Enter one displayed private IPv4 address without a port and the 32-character key. Save the connection.
4. Create a sample quest on each device. Choose **Sync now** and check both lists. A second exchange may be necessary because the PC returns its last saved snapshot while merging a new request.

The PC listens on TCP 48763 while hosting. Guest Wi-Fi can block device-to-device traffic. Keep the port private. To stop hosting choose **Local only** and save. Android can keep recording changes while Windows is off.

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

Together uses a separate room for two Windows users and an optional linked Android phone. The self-hosted personal sync relay does not provide rooms. Both cloud endpoints start blank.

1. Use a fresh Supabase test project. On the Windows host, run `pwsh -NoProfile -File ./windows/setup-room.ps1` from the camp directory with PowerShell 7.2 or newer. The script stores a separate Windows-protected owner profile and prints only the policy digest. Repeating the command reuses that profile.
2. In a private copy of [together.sql](../../camp/server/together.sql), replace `__DUO_OWNER_DIGEST__` with the printed digest. Apply that file once, then apply [pocket.sql](../../camp/server/pocket.sql) once. Keep the original templates unchanged.
3. In a local copy of [duoConfig.json](../../camp/src/duoConfig.json), set the project URL and publishable key. Leave `guestOnly` false for the host build. Set it to true for the partner build. Rebuild the web client before packaging each edition. Keep configured builds and edits out of public commits.
4. Open **Together** on the host and create an invite. Send the DUO code privately. The other person has 15 minutes to join. Each person chooses whether to share distraction alerts during a focus round. **Stop partner alerts** leaves local reminders on.
5. To link your own phone, open **Together > My phone** on the host. Enter the one-time phone code in Together on Android within ten minutes. Unlinking the phone leaves the two PCs connected.

Disconnecting a room clears shared content for both people once online. Use a test room to try this. Personal sync has its own settings and credentials.

## Optional self-hosted relay

The [server directory](../../camp/server) contains a single-household Python relay with SQLite and a Caddy HTTPS proxy. On a host you maintain, point a domain at the host and set `CAMP_DOMAIN` and `CAMP_TOKEN` through private environment settings. Use a random URL-safe token of at least 32 characters. Start Docker Compose from that directory with `docker compose up -d --build`. Back up the persistent volumes and limit requests at the gateway.

On both devices choose **Private HTTPS server**. Enter the HTTPS origin, server token and a different encryption password of at least 16 characters. The relay accepts GET and conditional PUT at `/v1/camp`.

## Recovery and limits

- Android sync runs while the app is open. A remote alarm edit must reach Android before it can ring there. Local alarms remain independent.
- Ordinary record conflicts use timestamps and a record ID tie-breaker. Keep device clocks accurate. Simultaneous edits to one record can overwrite one another.
- The snapshot limit is 12 MiB, including encoding. Large photo collections can exceed it. Keep a separate backup.
- For a stuck trip, reopen both apps, confirm the same connection method and run a manual sync. If the sender closed before uploading, the recipient must wait for it to reopen.
