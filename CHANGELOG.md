# Camp release history

## Moonrise request inbox

- Type `/request` or `/req` in Moonrise and submit a feature idea, bug report, or other request. It appears in the chat and in the room host’s Camp home inbox. On Windows, right-click a pet and choose **Request inbox** while Camp is running to open it directly.
- The host can resolve or reopen requests from Camp. Requests are encrypted and stay in the inbox independently of chat history. The inbox holds 24 requests and clears the oldest resolved ones first as new requests arrive.

## Web build 25 and Miso 3.7.38 | Chat stays open

- Moonrise chat, emotes, meows, reactions, photos and stars stay available at any time on every paired device, including during study blocks and exams. The temporary break-only chat lock from web build 24 and desktop 3.7.37 is removed.
- The lecture-first plan, guided study steps, 120-minute timers, 20-minute NSDR/yoga nidra breaks and 30-minute Miso water cues remain unchanged. Water cues still skip exams and pause with the timer.

## Web build 24 and desktop 3.7.37 | Lecture-first days and protected breaks

- A private lecture-first plan can be read from `%LOCALAPPDATA%\MinehealthCamp\lecture-plan.json`. It stays out of source commits and update packages. Each teaching block guides watch, worked example, attempt and correction with linked PCM written questions. Timers include 120 minutes and the plan defaults to 120 minutes of work and 20 minutes of rest.
- During study blocks and exams, chat, emotes and meows pause on Windows and in Moonrise. They reopen during breaks and restore unsent drafts. The AI study tutor remains available.
- Miso offers a gentle water cue every 30 active minutes during focus timers, linked Camp sessions and lecture blocks, skips exams, and shows a pixel-art sip animation or a small drop badge. The water counter is hidden on Home and habits while the lecture plan is active.
- Windows and Miso 3.7.37 read the private plan; Windows passes it to the web client and Miso loads it directly. Android stays on native 3.7.32 and receives web build 24.

## Miso 3.7.36 | Desktop playground

- Stay here clears motion immediately. The pets keep their spots during visits from butterflies, grooming, naps and pointer reactions. Micro reduces the width and height of the sprites by a quarter from Mini.
- Slower routines give the pets longer between activities. Miso, Pip and Mochi take turns with draggable yarn, meet before touching paws and walk up a screen edge in single file.
- Dragging a roaming pet carries release velocity into a damped slide or landing. A careful drop stays gentle. The web client remains on build 23.

## Web build 23 and Miso 3.7.35 | Start and return

- Answer from Home, then write a related problem. Forty new Maths, Physics and Chemistry questions include worked steps and partial self-marking. Guided work stays separate from independent marks.
- Mochi can notice a missed start, recognise a return and change the next suggestion after another distraction. All-day coaching includes time spent building or customising the app. Break and paper controls silence coaching.
- Optional Command Code coaching can choose a practice method. Local recovery still works offline. Windows and Android keep their 3.7.32 shells.

## Web build 22 and Miso 3.7.34 | Study one question

- Start or resume one question from Camp, Boards, Focus or Mochi. Use a first-step cue, an example, a covered recall check or an optional short set. Launching directly into practice is a per-device choice.
- Guided and guessed answers return for review. Independent successes in One question earn a delayed check. A late review advances one interval. Boards keeps written work when you look at a worked answer.
- Mochi offers six ways to restart, a smaller follow-up and a paper fallback. During study, a soft limit can bring the usual check forward. The coach remains opt-in.
- Windows and Android use their existing 3.7.32 shells. Only the desktop companion receives a native update.

## Web build 21 | Board filters that compose

- Changing subject or question type right after **Next question**, or back to back, now applies every selection instead of letting a pending question or earlier choice overwrite it.
- Miso 3.7.33 and Boss Trail 3.7.32 receive this as an in-app web update; the native versions stay the same.

## Miso 3.7.33 | Stay-put pets, climbing and free fall

- Right-click any pet and choose **Stay here**, or check **Stay here · animate in place** under Pet & phone. Miso, Pip and Mochi stay on their spots while they keep breathing, waving, washing, kneading, playing peekaboo, chasing a firefly and napping. **Start roaming** or any playground game resumes movement.
- **Climb** sends the cats up to the top of the Windows work area a beat apart. They hang on, release, spread their paws and land. The climb also comes up automatically during roaming.
- Desktop play runs at 76% of its previous speed so footfalls, toys and reactions stay in sync. Miso 3.7.33 is a Miso-only update; Camp and Android remain on 3.7.32.

## Web build 20 | Pair your phone in one scan

- On the Windows Room host, choose **Device sync + Room** to create a single encrypted, one-use QR. Android accepts it in Device sync and Room. You can still pair each service separately.
- Android shows the Room link above Quick access. If the Room request fails after personal sync is configured, retry it from the same dialog without scanning again.
- This in-app update runs on both platforms. The native version remains 3.7.32.

## Boss Trail 3.7.32 | Mochi’s focus settings and faster releases

- Double-tap Mochi to open the coach. Right-click for settings, a small goal or an offline preview. Check-ins and follow-ups now come from Mochi, with a direct settings button on her portrait. Existing schedules, monitoring choices and AI preferences carry over.
- Both Windows apps and foreground Android check for releases every 30 seconds. The Android updater looks for a newer build before offering an older cached APK on launch and schedules retries after a slow request finishes.
- The combined publisher checks the staged source and web bundles, then advances all three native channels and both web feeds together. Version 3.7.32 ships web build 19.

## Boss Trail 3.7.31 | Focus coach, Mochi and update prompts

- Windows Miso can check in every 30 minutes during study or all day. Set per-app time goals, identify study videos, or choose a reason for feeling stuck and start a short goal. AI questions are optional. No apps are blocked.
- Pip and Mochi join the desktop by default. Previous versions saved the same value for an untouched default and a hidden Pip, so older installations show Pip once on upgrade. Both pets can be toggled independently. Mini fits all three pets and triple-tapping either roaming cat triggers a paw swipe.
- Minehealth shows current and available versions at home. Select the arrow over any pet for Miso’s update dialog. Automatic checks run every minute while the Windows apps are running or Android is in the foreground. Later postpones automatic installation for ten minutes.
- Windows, Miso and Android use build 30731 with web build 18.

## Boss Trail 3.7.30 | Windows sign-in

- Miso Settings can start both Minehealth and Miso at Windows sign-in. Each app can also be enabled or disabled separately for the current Windows account.
- Upgrades refresh existing shortcuts. Minehealth can repair an older standalone Miso shortcut when a verified pet update is installed. A missing shortcut stays off until enabled.
- Windows and Miso use build 30730. Android stays on 3.7.29 and both platforms retain web build 17.

## Boss Trail 3.7.29 | Android Moonrise, desktop updates and Room recovery

- Camp and Miso check both installed Windows apps together. Either can stage both updates. Each restarts when safe and a closed app uses the update on launch. This release checks every five minutes on Windows and in the foreground on Android. A failed download retries after a minute.
- Automatic pet movement no longer postpones a ready update. Moonrise offers a restart button and waits while you have an unsent draft, an attachment or a send in progress. Empty background chats stay closed after restart.
- Camp retries opening its local Room connection if an old request still holds it. Miso keeps drafts through brief interruptions and resumes sending after confirming the same pairing. Web build 17 keeps the local room handle across handoffs.
- Android 3.7.29 adds Quick access on the settings gear, a star for unread messages and optional silent Android alerts without a preview. Linked phones can type, reply, react, share photos and small GIFs and send meows. Both platforms hide previously viewed messages on dismissal and support temporary history reveal.

## Boss Trail 3.7.28 | Cat loops and live typing

- Device sync verifies personal codes before saving. If an older code was rejected, **Show pairing QR** can restore a verified code from the original PC after confirmation. Android receives web build 16 on native 3.7.19.
- Moonrise on Windows adds two-way typing, ten cat GIFs, animated file attachments, expanded color emoji and Discord-style shortcodes. Both PCs need the desktop update.
- The live channel prompts a sync when a write finishes. The offline queue and periodic checks stay active. Unchanged polls skip message bodies, and unchanged rows reuse decoded images and animations.

## Boss Trail 3.7.27 | Standalone Moonrise

- Miso now syncs the paired room without Camp running. Password-protected installations require explicit permission in Room. Both desktop cats offer Send meow and show a mint arrow for a Miso update. Camp shows an arrow on the settings gear.
- Moonrise gains color emoji in drafts, per-message reactions, a private system notice for the latest shortcut opening, resize handles, maximize, minimize to the pet and keyboard zoom.
- Web build 15 replaces the Morse editor with Notes saved on the current device. Stickers, tasks and focus sessions stay shared. Android stays on native 3.7.19.

## Boss Trail 3.7.26 | Pip’s star

- Incoming Moonrise texts, replies, emoji and photos light a small pixel star over Pip on Windows. It follows Miso when Pip is away. Opening Moonrise clears it on that PC.
- The star survives restarts and quiet periods. The meow moon can appear alongside it. No preview, name, count or sound accompanies the star.
- Camp and Miso update together on Windows. Web build 14 also reaches Android, which stays on native 3.7.19.

## Boss Trail 3.7.25 | Moonrise and Room privacy

- The code opens a separate partner conversation. Camp keeps private texts, emoji, replies and images out of Morse notes, message badges and ordinary emote history. Existing 3.7.24 chat items move to the encrypted thread at sync. Update all devices.
- The desktop menus no longer offer a Morse inbox. Open **AI study chat** for Miso. Camp’s tray uses the valley scene and follows the Windows theme.
- Moonrise adds light and dark themes, search, quoted replies, image paste and drop, and an optional local shortcut. Dismissal clears unsent drafts, previews and search. Locking Windows also hides the window.
- The Windows bridge now accepts full-size photo requests. Meows use a recording of a real cat and share a ten-minute cooldown. A Moonrise meow plays without posting a public emote.
- Web build 13 reaches Windows and Android. Android stays on native 3.7.19. Moonrise is a Windows feature.

## Boss Trail 3.7.24 | A private chat with your partner

- The secret chat window now talks to your partner through your encrypted room. Send text, color emojis from the full-window board, images and a gentle meow. A private code opens it and `'` hides it instantly.
- Miso’s Command Code study chat is back in the **Chat** tab and right-click menu. Its chat recovery buttons and image support are unchanged.
- The shared room shows the same chat text and images alongside emotes and Morse notes. Room payloads trim the oldest messages when large images arrive.
- Both Windows apps update through their existing feeds. Android stays on 3.7.19; web build 12 adds the partner chat to Camp.

## Boss Trail 3.7.23 | Chat focus and a clearer meow moon

- The private chat takes keyboard focus as soon as it opens, so typing continues in the message box without clicking.
- The pixel moon that appears above Pip for a partner’s meow is larger and easier to see.
- Both Windows apps update through their existing feeds. Android stays on 3.7.19 and web build 11 is unchanged.

## Boss Trail 3.7.22 | Secret chat, meows and a new tray

- Camp for Windows has a themed tray menu with Miso’s portrait, **Open Minehealth** and **Quit**.
- Miso’s chat is a separate floating window. A private code opens it, and pressing `'` anywhere hides it instantly. The chat adds a full-window color emoji board, large emoji messages, image attachments for Command Code, and softer message transitions.
- Send a gentle meow to your partner from **Send emote**. Meow rests for 10 minutes between sends; your partner hears the meow and sees a pixel moon above Pip.
- Both Windows apps update through their existing feeds. The Android app remains 3.7.19; web build 11 brings the meow emote and partner peek to Camp.

## Boss Trail 3.7.21 | Command Code connection fix

- Miso and Camp on Windows forced an invalid TLS setting, so Command Code requests closed during the secure connection and showed only the offline reply. Both apps now use TLS 1.2 and receive online replies.
- The desktop self-test checks the secure transport setting so the regression cannot return.
- Both Windows apps update through their existing feeds. Android stays on 3.7.19 and web build 10 is unchanged.

## Boss Trail 3.7.20 | Miso’s desktop menu

- Right-click Miso or Pip for a portrait, a status line and three illustrated play commands. Study, partner and desktop shortcuts share the same menu.
- Miso and Camp on Windows open a fresh Command Code connection for each request. After an interruption, choose **Edit question** or **Retry online** in Miso. A retry replaces the offline reply and keeps the question in the chat once.
- Both Windows apps update through their existing feeds. Android stays on 3.7.19 and web build 10 is unchanged.

## Boss Trail 3.7.19 | More frequent update checks

- Windows Camp and Miso check at launch and every 15 minutes while running. Android checks every 15 minutes while Camp has focus and catches up when you return.
- Existing installations use their previous schedule to discover 3.7.19. Automatic installation still waits for idle time. Web build 10 is unchanged.

## Boss Trail 3.7.18 | A quieter playground

- Miso and Pip slow their walk from 83 to 59 screen units per second. They pause before changing direction, settle into a 12-second nap and stretch as they wake.
- Right-click a roaming cat and choose **Watch butterfly**. The cats share a single butterfly, crouch and leap a beat apart. A yarn catch ends with a paw on the ball. After two rounds of paw taps the cats lean in and make up. Neither cat spins.
- Web build 10 brings slower sprite cycles, calmer pats and emotes, and a butterfly that Miso follows in Camp and in **Miso’s den** on Windows and Android. Existing motion preferences still apply.
- The Windows self-test checks 150 seconds of solo and paired play at three sizes and four frame rates. Browser tests cover motion preferences and the new den control.

## Boss Trail 3.7.17 | Automatic installation

- Web build 9 refreshes after 30 idle seconds on Windows and Android. It waits for edits, focus sessions and open questions, then finishes pending local writes.
- Windows Camp and Miso verify the downloaded executable again and start it automatically. The replacement waits for the previous process to close. Background apps stay in the background.
- Android starts installation of automatic downloads while idle in the foreground. Android controls confirmation and reopening. When notifications are allowed, a tap can return you to Camp if Android blocks reopening.
- Earlier versions still need one final manual restart or installation to enable this behavior.

## Miso 3.7.16 | Desktop cats

- Slow the normal stroll by about 10%. Miso and Pip ease into a walk, plant each paw in turn and leave room for each other at the screen edge.
- Redraw all five roaming coats with expressive eyes, ear flicks, striped tails, white socks and swinging bells. Watch for tucked paws during naps, a spinning yarn ball and little pink paw pads during play fights.
- Check movement at three sizes and four frame rates in the Windows self-test. The preview in the README uses frames from the desktop renderer over an illustrated background.
- Only the Miso update channel changes. The Windows Camp app and Android APK remain on 3.7.15 with web build 8.

## Boss Trail 3.7.15 | Windows, Miso and Android

- Bundle web build 8 and both desktop cats. Choose **My cat → Bring Pip along** to play while a timer runs. **Pause play during focus** is optional.
- Invite a partner from your original Windows PC or authorized Android phone. Link the second device from the shared room without asking your partner to rejoin.
- Check for Windows updates from **App updates**. Manual checks on Windows and Android request fresh release information.
- Retry a mismatched web download once if a newer signed manifest is available. Keep the existing version when verification fails.
- Add release checks for the update controls, QR camera, study plans and public configuration.

## Android 3.7.3 | Community compatibility update

- Removed the Accessibility service from this APK, including the Shorts blocker and automatic scroll tolls.
- Added **Boards → Limits** with guidance for YouTube reminders. Forest reminders remain optional.
- Preserved the Community application ID and signing certificate. Windows stays on 3.7.1.
- See the [build guide](docs/camp/BUILD.md#android) for this variant and the previous full build.

## Android 3.7.2 | Optional Shorts guard consent

- Explain what the guard reads, which actions it takes and what enters optional personal sync.
- Require consent before inspecting screen controls. Existing users should reopen Boards → Guard to review access.
- Keep the Community signing identity. Windows remains at 3.7.1 and Miso at 3.7.0.
- Google Play Protect may still block installation. This version has not been verified on a physical phone.

## 3.7.1 | Learn before practising

- Choose a chapter, read an ungraded worked example, then retry or skip.
- Updated the practice layout for phones and desktop.
- Added optional Windows question drafts through Command Code. Review the result before saving.
- Includes Miso 3.7.0. Community builds still require a configured relay for Room.

## 3.7.0 | Board practice

- Added 158 editable questions, timed starts, mistake reviews and four daily cat bosses.
- Added optional Android Shorts guard, desktop browser filter and four offline sound loops.
- Updated the Android icon, Morse notes and study room. See [downloads and pairing](README.md#download-minehealth-camp).
- Windows builds are unsigned. Physical Android blocking, Edge and live two-PC pairing still need testing.

## 3.6.3 | Camp and Miso release candidate

- Added [Windows and Android downloads](README.md#download-minehealth-camp), checksums, installation instructions and pairing steps. The community Android package has its own application ID.
- Water bottles log a glass on tap and show progress toward the daily target. Animated alarm bells, hourglasses, flames and button feedback respect reduced motion on the dashboard.
- Brought the fullscreen fix to the sign-in screen. F11 toggles the window and Escape restores it.
- Added a private preview of all 16 emotes and a Morse inbox inside the Windows cat for configured rooms. Notes hide again after 15 seconds.
- Added touch, pointer, navigation, water undo and reduced-motion checks. Physical Android testing, live two-PC delivery and Windows signing remain open.

## 3.6.0 | Stillwater Lake

- Start with a local profile and optional device password. Set four daily targets, choose a water reminder count and revisit your numbers in My goals.
- Create, filter, prioritize and edit personal to-dos. Focus on one task, earn XP and celebrate level changes with Miso.
- Follow timed NSDR, yoga nidra or meditation cues at three quiet spots. Pausing preserves the remaining time. Early exits earn no XP.
- Move the focus room to the lake and keep the growing tree, including in Together. The original 90-minute timer and 20-minute break still work.
- Let Windows Miso include a previewed daily summary in chat. Choose a Flash model, test the connection and control study-plan sharing independently.
- Android includes the updated web client and direct emotes. The tests cover local sign-in, opt-in and revocation, guided sessions, XP and three viewport widths.

## 3.5.0 | Miso emotes

- Preview 16 animated Miso stickers and send one directly to your paired partner from Together or the den. The Windows cat also opens the picker from its context menu.
- Replay and reply in the shared history. Emotes queue during outages, respect quiet focus and mute controls, and include a Morse caption for older clients.
- Added simulated PC and phone checks for replies, reconnect, preview privacy and quiet delivery.

## 3.4.0 | Miso's focus forest

- Grow a five-stage tree beside the Windows cat. Collect four tree varieties, pause a round or preview a reminder privately.
- Use a standalone timer or follow Minehealth and Together. Accept a nudge, send a leaf or stop sharing for the round.
- The standalone repository ships with a sample schedule, empty service settings and separate Windows host setup. Android remains on 3.3.

## 3.3.0 | Focus across devices

- Added personal timer sync, forest progress, optional distraction reminders and phone linking for Together.
- Added tests for phone updates, offline recovery, consent changes and session expiry.

## 3.2.0 | Together

- Added invitations, shared tasks, Morse notes and joint focus rounds.
- Kept private activity separate from the room.

Earlier entries describe the original [Minehealth project](https://github.com/Stormynubee/Minehealth).

## 3.1.0 · Miso travels

- Send Miso from Windows to Android, request a return trip and see when the other device acknowledges arrival.
- The WPF pet follows the travel state through a local marker. The tray menu stays accessible while Miso is away.
- Added a Supabase relay option alongside local storage, private Wi-Fi and the self-hosted HTTPS relay.
- Added checks for a rejected pairing code, an offline return, a restart during travel and a two-way Wi-Fi exchange.
- Repository builds use a sample calendar, blank cloud settings and opt-in desktop focus monitoring.

## 3.0.0 · Base Camp

- Reworked the shared Windows and Android interface with three landscapes, a custom pixel font, a mobile navigation bar and grouped tools.
- Added the cabin focus room, separate phone tabs for timer and schedule, coat previews and trophy progress.
- Kept the existing IndexedDB format and the 90-minute focus and 20-minute rest defaults.

## 2.0.1 · Native hosts

- Added desktop and phone hosts around the shared client, with local records, alarms, encrypted backups and LAN pairing.
- Kept the original web dashboard and its API available separately.
