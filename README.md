🍪 **cookie**

<p align="center">
  <img src="docs/camp/cover.jpg" width="100%" alt="Minehealth 3.6 — Miso the calico cat in a pixel-art valley at sunset">
</p>

<h1 align="center">Minehealth Camp</h1>
<p align="center">
  Plant a tree for your next study block. Grow a forest with Miso, solo or with a friend.
</p>
<p align="center">
  <a href="docs/camp/BUILD.md"><img alt="Windows x64" src="https://img.shields.io/badge/Windows-x64-92ccff?style=flat-square&amp;labelColor=20243d"></a>
  <a href="docs/camp/BUILD.md#android"><img alt="Android 8+" src="https://img.shields.io/badge/Android-8%2B-b0ee78?style=flat-square&amp;labelColor=20243d"></a>
  <a href="docs/camp/SYNC.md"><img alt="Storage local first" src="https://img.shields.io/badge/Storage-local%20first-fbd389?style=flat-square&amp;labelColor=20243d"></a>
  <a href="CHANGELOG.md"><img alt="Boss Trail 3.7.32" src="https://img.shields.io/badge/Boss_Trail-3.7.32-cdb4ff?style=flat-square&amp;labelColor=20243d"></a>
</p>
<p align="center">
  <b><a href="https://github.com/Stormynubee/Minehealth-Camp/archive/refs/heads/main.zip">Download source</a> · <a href="#download-minehealth-camp">Install Camp</a> · <a href="docs/camp/BUILD.md">Native builds</a> · <a href="docs/camp/SYNC.md">Pair devices</a> · <a href="CHANGELOG.md">Changelog</a> · <a href="CONTRIBUTING.md">Contribute</a></b>
</p>

## Download Minehealth Camp

### Boss Trail 3.7.32

**[Windows x64 with Miso](https://github.com/Stormynubee/Minehealth-Camp/releases/latest/download/Minehealth-Boss-Trail-Windows-x64.zip)** · **[Android APK](https://github.com/Stormynubee/Minehealth-Camp/releases/latest/download/Minehealth-Boss-Trail.apk)** · [Release notes and checksums](https://github.com/Stormynubee/Minehealth-Camp/releases/latest)

On Windows, extract the ZIP and run **Minehealth-Boss-Trail.exe**. The optional desktop companion keeps the filename **Miso-3.7.0.exe** for existing shortcuts. In 3.7.32, either running app checks both installed Windows apps at launch and every 30 seconds, including in the tray. Each verifies its own signed build and restarts when safe. A closed app picks up a staged update on its next launch. From 3.7.17 onward, both apps restart themselves to apply a verified update when idle. If you are upgrading from an earlier version, quit each app from the tray and reopen it once after the download. Windows may show a publisher warning because the executables lack Authenticode signatures.

**Start both apps with Windows.** On each PC, open **Miso → Settings → Desktop → Start both at sign-in** once. Keep the extracted apps together. Minehealth opens its main window and Miso appears as the desktop pet. Each shortcut uses the latest verified build available locally, even offline. The two checkboxes let you turn either one off. If Windows has disabled an entry, enable it in **Settings → Apps → Startup**. These choices stay on that Windows account.

Boss Trail 3.7.32 for Android 8+ includes web build 19 and checks for signed updates every 30 seconds while in the foreground and catches up when you return. Tap the gear and look at **App updates** for a manual check, installation or a fresh download. From 3.7.17 onward, automatic downloads install when Camp is idle in the foreground. Android may require approval or a tap to return to Camp. Older versions need one last installation through **App updates** or a fresh launch. Internet sync is optional. Updates work without PC pairing.

**Review an update** on Camp’s home screen or select the mint arrow above a pet. Compare the current and latest versions, then choose **OK** to apply a verified download or **Later** to postpone automatic installation for ten minutes. Older installations still use their previous polling interval and interface until they upgrade. The Windows apps and the Android app each need internet access.

Camp waits for 30 seconds of inactivity and pauses updates during active timers, open questions and unfinished edits. Complete or clear drafts and return to Camp to let it update. Miso waits for drafts, sends, active focus sessions and focused chats. Automatic pet movement no longer delays its restart. An inactive chat with no draft can close for the update. Use the shortcut to reopen it. A restart button appears in Moonrise when an update is ready.

Keep your previous app installed. If Android offers **Install** instead of **Update**, save an encrypted backup in the old edition first, then import it in Boss Trail under **Backups**. Verify your data before switching.

### Community builds

**Android 3.7.3 · Windows 3.7.1 · Community release candidates** &nbsp; · &nbsp; [All downloads](https://github.com/Stormynubee/Minehealth-Camp/tree/downloads-v3.7.3) &nbsp; · &nbsp; [SHA-256 checksums](https://raw.githubusercontent.com/Stormynubee/Minehealth-Camp/downloads-v3.7.3/SHA256SUMS.txt)

| Your device | Download | What you get |
| --- | --- | --- |
| Windows 10 or 11 · x64 | **[Download Windows ZIP](https://raw.githubusercontent.com/Stormynubee/Minehealth-Camp/downloads-v3.7.3/Minehealth-Windows-3.7.1.zip)** · 17.4 MB | Minehealth, the floating Miso desktop pet and a quick-start guide |
| Android 8 or newer | **[Download Android APK](https://raw.githubusercontent.com/Stormynubee/Minehealth-Camp/downloads-v3.7.3/Minehealth-Community-3.7.3.apk)** · 13 MB | Minehealth with alarms, focus sessions and an in-app Miso |
| Developer | [Source code](https://github.com/Stormynubee/Minehealth-Camp/archive/refs/heads/main.zip) | [Build instructions](docs/camp/BUILD.md) for the web and native clients |

The community downloads start offline with a sample timetable. No account is needed. You can pair your own devices over private Wi-Fi. **Together, remote partner messages and always-on sync require a configured relay.** These Community builds ship without a configured relay. If you received a paired personal or partner edition, use the matching update from your host.

> **Android 3.7.3** uses no Accessibility service. It keeps optional Forest reminders and removes automatic Shorts blocking and social app interruptions. Keep Play Protect enabled. Installation on a physical phone has not been verified.

### Start with one question

On web build 24, open **Camp → Study one question**. You can also start from Boards, Focus or a local Forest nudge. Leave the timer off if it gets in the way. Choose **Open here on launch** to go straight to a question after unlocking this device.

1. Read the prompt and try one step from memory. **First step** gives a cue. **Show an example** uses a different problem. Cover it, then try yours. The 68 built-in quick checks have individual cues and examples. Other questions use general study prompts for their subject.
2. If you lose your place, choose **I lost focus** or **Save for later**. Camp keeps the question, choices and help on this device through the current study day (IST). A question edited or hidden on another device may change the selection.
3. After an answer, check the explanation. **Cover and recall** lets you try again without changing the first result. Stop with **Finish here** or continue. After three attempts, take a break or try a written question where available.

Camp uses your review queue, active focus target, imported study block and next exam. **Pick for me** also rotates subjects when there's no plan. Changing subjects here leaves your Boards filters alone. Answering counts in Boards. Opening a timer, checking a hint or accepting a nudge earns no credit. Guided answers and guesses stay separate from independent successes.

[How review works and what informed these choices](docs/camp/PRACTICE.md)

### Lecture-first pre-board days

On your PC, Minehealth can read a private `lecture-plan.json` from `%LOCALAPPDATA%\MinehealthCamp\`. Each teaching block guides 50 minutes of watching, 30 minutes of worked examples, 30 minutes of unaided attempts and 10 minutes of correction. Study blocks last 120 minutes with 20-minute breaks, including NSDR and yoga nidra, and each night leaves at least eight hours away from the desk. The file is never included in source commits or update packages.

Moonrise chat, emotes and meows stay available at any time on every paired device, including during study blocks and exams. Miso offers a water cue every 30 minutes during focus and custom study blocks, or at the end of a 20–29 minute round. It pauses with the timer, skips exams and can wait up to three minutes behind another card. Use **Alarms → Water breaks** for separate scheduled reminders outside study. Timers include 120 minutes. See [Private study schedules](docs/camp/BUILD.md#private-study-schedules) for the file format and tests.

### Fight your way along the Boss trail

In a build from this checkout, open **Camp → Boss trail** or **Boards → Boss trail**. Choose a subject or mix all five. Miso starts with three hearts. Pick a move before answering each quick check.

- **Strike** deals one damage on a correct answer. Every correct answer restores one power, up to two.
- **Shield** spends one power to block a miss. Use it when the boss threatens two hearts.
- **Starburst** spends two power to deal three damage if you're right.

Each first win earns 50 XP and opens the next stage. Replays keep your earned XP. Battle answers count toward the daily boss, and misses return through the Boards review queue. Personal sync and encrypted backups include your active fight, answers and unlocked stages. After pairing, Boss Trail syncs automatically. Keep Camp running on the PC and open the fight on your phone. Wait for the same turn and question before switching. [Battle sync guide](docs/camp/SYNC.md#boss-trail)

### Start with a chapter you know

Open **Boards**, pick your subject and use **All chapters** to select a topic. Choose **Learn first** to read a worked example without scoring. Cover it and click **Try it myself** to keep your working and record a guided attempt, or **Skip ungraded** to move on. **Start 90s** begins a timed attempt. If a chapter has only one item, add another in **Bank → New**.

On Windows you can optionally draft a new written question. Configure your own key in **Miso → Settings**, then open **Boards → Bank → New**. Enter the subject, chapter and marks, leaving the question and solution blank. Expand **Draft with Command Code → Generate one example**. This sends the topic, subject and marks to Command Code using your credits. Check the answer, edit it and choose **Save & practise**. No automatic changes to existing questions. Manual editing works offline. Android can receive saved questions through personal sync.

On Android, open **Boards → Limits** for instructions on setting YouTube’s own Shorts reminder. It can be dismissed. Forest can still nudge you during focus sessions if you grant usage access. On Windows, see the [optional browser extension guide](Shorts-Guard/README.md).

### Connect to your partner from Windows or Android

Use Boss Trail web build 17. Open **Room** with the blue gem. Both Windows users can use the same [Windows ZIP](https://github.com/Stormynubee/Minehealth-Camp/releases/latest/download/Minehealth-Boss-Trail-Windows-x64.zip). Extract it, run **Minehealth-Boss-Trail.exe** and check for updates.

1. **On your host PC or phone**, select **Create invite → Copy invite**. Send the DUO code privately. For first-time Android setup, use your private HOST code or scan the QR under **Room → Set up Android host** on the original PC. Confirm **Enable hosting**.
2. **On your partner’s PC**, copy the invite and select **Room → Paste & join** within 15 minutes. If clipboard access is unavailable, paste the code in the box and press Enter.
3. **On the shared desk**, add a task. Have your partner check it off or send a note. Both devices remember the connection after restarting.

#### Use both of your devices with one invite

- **One scan for your own phone** (web build 20 or later on both devices). On the Windows PC that started the Room, open **Device sync → Show pairing QR → Device sync + Room**. On Android, choose **Scan PC code**, leave Room checked and tap **Pair devices**. Look for **Phone linked to Room** near Quick access. You can also start from **Room → My phone → Pair both with one QR**.
- **Room only, started on your PC?** Choose **My phone → Create phone code**. In Room on Android, scan the QR and tap **Link this phone**. If hosting is already enabled, expand **Already connected on your PC?** first.
- **Started on your phone?** On your own PC, choose **Room → Join my phone’s room**. On Android, open **My PC**, scan the QR and select **Allow my PC**. On the PC click **Finish linking**.

Your partner stays connected. **Unlink** removes only the extra device. **Disconnect** clears the shared room for both people. Only share DUO invites. Keep all device codes, QR images and personal sync credentials private.

<details>
<summary><b>Watch the four dashboard icons in action</b></summary>

![A bottle fills on tap, the alarm rings, the hourglass flips and the streak flares](docs/camp/controls.gif)

This short recording holds the dashboard in place to show each animation. In Camp, the clock, hourglass and flame also open their screens.

</details>

### Set up your Windows PC

1. Download the Windows ZIP above. Right-click it, choose **Extract All** and pick a folder you plan to keep.
2. Open **Minehealth-3.7.1.exe**. Choose your nickname and daily goals. If the app asks for [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/en-us/microsoft-edge/webview2/), install the x64 runtime from Microsoft.
3. Open **Miso-3.7.0.exe** from the same folder. Drag the cat to a corner. Right-click Miso and choose **Focus forest**, then **Preview nudge** to try the animation privately.
4. Press **F11** to toggle fullscreen, including on the welcome screen. **Esc** exits fullscreen. Closing the window leaves Camp in the system tray so alarms can run.

> [!IMPORTANT]
> The Windows executables are unsigned. Download them from this repository and check the [published hashes](https://raw.githubusercontent.com/Stormynubee/Minehealth-Camp/downloads-v3.7.3/SHA256SUMS.txt). If your device blocks the app, keep its protections enabled and review the source or ask your administrator.

### Set up your Android phone

1. On your phone, download the Android APK above. Open it from **Files → Downloads**.
2. If Android asks, review the source before allowing that browser or file manager to install this APK. Choose **Install**, then **Open**. You can turn that permission back off afterwards.
3. Allow notifications for reminders. If you use precise alarms, grant **Alarms & reminders** when prompted. Set an alarm a few minutes ahead and test with your screen locked. Alarm times currently use **India Standard Time**.
4. Usage access is optional. Enable it only if you want distraction reminders during a focus round. Android can identify supported foreground apps. It cannot identify the video inside a browser.

### Your first five minutes

- **Plant a tree.** Pick 25 minutes for a short test or use the default 90-minute focus round and 20-minute break. Tap the hourglass to open Focus, the flame for rewards or the clock for alarms.
- **Log a glass.** Tap the water bottle or **+**. Watch it fill toward your goal. Tap **−** to undo. Controls respect the device’s reduced-motion setting.
- **Pair your PC and phone.** Connect both to the same private Wi-Fi. On Windows open **Settings → Host on my private Wi-Fi → Save connection → Show connection details**. On Android choose **Pair with my PC** and enter the private address and key. Select **Sync now** and try a test quest. [Pairing and hosting guide](docs/camp/SYNC.md)
- **Study together.** On a [configured build](docs/camp/SYNC.md#together), open Room (the blue gem) on the host PC and create an invite. Your partner joins with the DUO code within 15 minutes. Keep your personal sync and PHONE codes private. Right-click the Windows cat to send an emote. Room’s Notes stay on this device.
- **Update safely.** Export a backup on each device. Quit older copies of both Windows apps from the tray before starting new ones. On Android install the matching edition over your current copy. If Android reports a signing conflict, keep the installed copy and its data.

<details><summary><b>Check a download in PowerShell</b></summary>

Open PowerShell in the folder containing your download and run the line for your file. Compare the result with [SHA256SUMS.txt](https://raw.githubusercontent.com/Stormynubee/Minehealth-Camp/downloads-v3.7.3/SHA256SUMS.txt).

```powershell
Get-FileHash .\Minehealth-Windows-3.7.1.zip -Algorithm SHA256
Get-FileHash .\Minehealth-Community-3.7.3.apk -Algorithm SHA256
```

</details>

## Stillwater Lake

![The new sign-in screen, looking across the water at dusk](docs/camp/sign-in.png)

Pick a nickname after the splash screen, then set a pace for water, tasks, focus and quiet time. The optional password locks this copy of Camp when it opens. If your plan already lives on another device, choose **Continue with current settings** and [pair your devices](docs/camp/SYNC.md) before editing goals.

* **To-do list** keeps personal quests in one place. Star a priority, give it a date or send it straight to the timer. Completing a quest earns 25 XP. Reopening it reverses the award.
* **Quiet time** offers NSDR, yoga nidra and meditation with timed cues. Turn on spoken prompts where supported. A completed session earns two XP per minute.
* **My goals** shows today’s totals and reminder count. Review exactly which numbers can go to [Miso’s optional coach](docs/camp/BUILD.md#command-code). Sharing starts off.

## A day at camp

Start with one quest. Camp shows the current study block, time remaining, water count and next alarm. Check off a task to earn XP. When it’s time to work, visit the lake and leave the rest of the dashboard behind.

![Base Camp with today's study block, water counter, quest log and habits](docs/camp/camp.png)

<table>
<tr>
  <td width="33%" valign="top"><img width="100%" alt="Camp on a phone" src="docs/camp/mobile.png"><br><b>Camp in your pocket</b><br>Log a glass of water or start a quest from the home screen.</td>
  <td width="33%" valign="top"><img width="100%" alt="Timetable showing protected sessions and breaks" src="docs/camp/plan.png"><br><b>Keep your breaks</b><br>Jump to the active block. KEEP protects core sessions. Use a + slot for one missed task.</td>
  <td width="33%" valign="top"><img width="100%" alt="Miso reading in a cabin with a selection of five coats" src="docs/camp/den.png"><br><b>Meet Miso</b><br>Pick a coat, play with the cat or send Miso to your other device.</td>
</tr>
</table>

## Mochi’s focus check-in

On web build 24, answer directly from Home, then write a related problem and check each mark. [How to study and recover after a distraction](docs/camp/PRACTICE.md).

On Miso 3.7.37, right-click Mochi and choose **Study one question**. With Camp running, unlocked and updated to web build 24, this brings the practice screen forward. Finish any open question or draft first. If Camp is disconnected, Mochi offers a paper exercise. Manual practice and **Small goal** work with monitoring off.

Type `/breathe` in Moonrise for a [fullscreen pause together](docs/camp/SYNC.md#take-a-minute-together) with automatic nature sounds and guided grounding exercises.

Right-click any Windows pet and choose **Features** for goal reminders, sharing, coaching, breathing, water reminders, movement and forest settings. Choose **Today’s goals** to write up to ten goals and tick them off. Miso asks at the first available PC activity each day (IST), including afternoon and evening starts. Active focus timers, breaks, exams and quiet periods take priority. Choose **In 15 min** to snooze. Closing the card or choosing **Skip today** dismisses it for today. A timed-out or interrupted card can return after 15 minutes.

In a linked room, **Save & share** publishes the list and checkmarks. Uncheck sharing to **Save privately** on this PC. Both partners can open **Room → Daily goals** on Windows or Android and edit their own list. The lists reset at midnight IST. Unpaired pets can still save goals locally.

On Windows, double-tap Mochi or right-click the bunny and choose **Focus coach settings**. Select **Small goal** or **Preview** from the same menu. Click Mochi’s portrait on a check-in to adjust the coach. If the bunny is hidden, open **Miso → Settings → Mochi · Focus coach**. Hiding the pet leaves coach settings unchanged. Preview the check-in without sending anything. New installations include focus timers and scheduled study by default. Select **All day** to include time outside sessions. Miso can run by itself with Minehealth closed. Snooze it for half an hour or stop watching from the pet menu.

Mochi normally checks in every 30 minutes. During a focus timer, core study block or enabled All day session, reaching a soft limit can bring that check forward. A Forest reminder enabled for an individual session can still appear with coaching on. Quick returns also catch sustained detours. With **All day** enabled, they include editors and time spent outside study pages without starting a timer. Choose **Paper 30m** or **Rest 10m** for quiet. Optional Command Code AI can select recall, an example or paper. Uncheck **Early limits and quick returns** for the original timing. Pausing a timer or taking a timer break suspends check-ins. Set a soft limit for YouTube, Discord, social apps, browsing and other apps. For a specific app, enter its process name and a minute limit under **App exceptions**. Zero marks a study tool. Limits reset at the check-in. No app is blocked. Mochi waits for activity when idle, except during full-screen YouTube. A video title can be ambiguous. Pick **For study** to correct a check-in for that page.

Choose **I’m stuck** and pick the closest obstacle. Try a step on your own, ask for a smaller one, or choose a timed check-in during coaching. **Try smaller** after a goal uses the same obstacle so you can pick up where you left off. A goal leaves your study timer intact. Optional AI questions and suggestions use your Command Code credits. Local prompts work without a key. [What stays on this PC](SECURITY.md#focus-reminders-and-together).

## Miso’s desktop playground

<p align="center"><img src="docs/camp/miso-walk.gif" width="816" alt="Miso and Pip walk, follow a butterfly, jump a beat apart and fall asleep against an illustrated evening sky"></p>

<p align="center"><img src="docs/camp/miso-menu.png" width="303" alt="Miso’s desktop menu with butterfly, yarn, play fight and shortcuts for study and shared rooms"></p>

Right-click either cat to open the menu. The portrait matches the cat you clicked. The line below the name shows the timer or roaming status.

**Room → Set status** shares an activity with your partner. You can set a custom status, pick a preset or clear it from either linked device. In Moonrise, click the status below the Windows title or tap the profile icon on Android. To use the 349 bundled emotes, update both PCs and the phone to 3.7.50 and web build 38. Open the emoji picker and choose **Packs** on Windows or select a collection on Android. [Status and emote details](docs/camp/SYNC.md#partner-status-and-emotes)

**Mochi → Breathe · 30s** opens a quiet Windows breathing exercise. Automatic resets start enabled with the local coach and early limits. Existing active coaches get this setting enabled once on upgrade. Change **Offer a 30-second breathing reset** under **Features**. The coach uses foreground app names and browser titles locally. It can mistake useful videos for distractions. It skips trusted activity, uses a 30-minute cooldown and never captures the screen for this feature. Supported video players may pause. Press **Esc** or switch windows to leave. Resume playback yourself. Your other programs and study timer keep running.

**Focus** can start a session from an unfinished timetable block and save a thought for your next break. **PCM → Practice rounds** offers cold recall, mistake repair and mixed questions for a loaded PCM bank. See the [focus tools](camp/FOCUS-AIDS.md) and [practice rounds](camp/PCM-ROUNDS.md) for examples, limits and research.

**Room → Admin panel** is available on the device that created the room. Update both PCs to Camp and Miso 3.7.49 with web build 37 or later. **Block typing** pauses the guest’s Moonrise composer after sync. **Allow typing** restores it and releases any queued sends. **Remove linked device** disconnects your extra device from Room. **Remove partner** closes the room for everyone and clears shared data from the server after confirmation. [Room controls and limits](docs/camp/SYNC.md#room-admin-panel)

**Moonrise on Android** uses the existing Room link. On the settings gear, enter `cookie` in **Quick access** and tap the arrow. If the phone needs a link, use **Device sync + Room** or the Room-only code under **Room → My phone** on the host PC. The gold star on the gear clears when you open the conversation. The bell in Moonrise opts into a silent Android star with no message preview. Android can delay alerts while the app is suspended and cannot deliver them through a stopped app.

**After closing Moonrise** on either platform, the next normal opening shows only new activity on that device. Type 🍪🍪 in an empty message box to reveal recent history until you exit. From 3.7.48 the earlier archive stays hidden in this view, even after sync. Spaces between the cookies are OK. Use **Older**, **Newer** and **Latest** to browse. If a device missed messages, keep the other linked apps open and tap **Sync history** on the device with the gap. On Android you can also enter 🍪🍪 directly in Quick access. Back, the close arrow, Escape and the apostrophe dismiss the phone view. Minimizing on Windows keeps your draft. Closing clears the view and draft while the encrypted room retains messages. Use a device lock for access control.

**Moonrise on Windows** opens with your typing shortcut while Miso is running. Pair in Camp’s Room once. After that, Miso can sync messages, photos, reactions, stars and meows while Camp is fully closed. If Camp has a password, unlock it and enable **Allow Miso to access Room** under Room → Stickers to allow access after exit. Changing the password resets this permission. With the desktop focused, type the shortcut without modifier keys, staying in the same window and allowing less than three seconds between characters. An active text field in another app can receive the same characters. On Miso 3.7.46 or newer you can also right-click a cat, choose **Settings**, enter the same code in **Quick access** and press **Enter** or **Open**. This masked field works even if Windows stops delivering the desktop shortcut. The key icon inside Moonrise replaces the default shortcut on this PC. Choose a unique sequence and keep it somewhere safe. The default is in the source history. The shortcut controls the window and does not replace locking your Windows account.

Update both Windows PCs for live typing and GIFs. **Typing…** appears under the title while the other person writes. It clears on send, when focus leaves the editor or after a short pause. The live channel only sends encrypted signals. If it drops, Camp continues checking for messages.

Choose **GIF** beside the smile to preview a cat loop or attach a local GIF. Add a caption and press **Send**. Local GIFs support up to 146 KiB, 800 pixels per side, 100 frames and four million total frame pixels. The picker includes 420 color emoji and six Miso expressions. Hover for supported shortcodes or try `:sob:`, `:skull:`, `:loaf:` and `:catjam:`. Shortcodes expand on send.

Right-click a message or hover and click the smile to react. Pick the same reaction again to remove it. Each shortcut opening shares a timestamped system notice with the other PC. Only the latest opening per side is kept. The shortcut itself stays local.

Drag Moonrise’s edges or corners to resize it. Double-click its banner to maximize or restore. Minimize keeps the draft off the taskbar until you use the shortcut again. **Ctrl + plus** and **Ctrl + minus** zoom the conversation and composer. **Ctrl + 0** resets zoom.

Press `'` anywhere on the ordinary Windows desktop or **Esc** inside Moonrise to dismiss it and discard unsent drafts. **Ctrl+F** searches the displayed page. Hover over a message to reply. Paste or drop a photo, or choose one with the image button. Photos are resized and converted to JPEG. A check mark means synced to the room. From 3.7.47, Moonrise saves chat on each device with no fixed message count or expiry. [Storage and recovery](docs/camp/SYNC.md#saved-moonrise-history) The moon or sun switches themes.

**Moonpeek** sits beside **Meow** in Windows Moonrise. To study together, both people click **Moonpeek → Choose screen & join** and approve a window or display once on their own PC. Once both people join, sharing continues without a time limit while both PCs stay connected. Click **Moonpeek** to post one picture of the other person’s shared screen in both chats. The bar shows the count and a **Stop** button. [How sharing, history and linked phones work](docs/camp/SYNC.md#moonpeek-study-sessions)

**A glowing gold star** appears over Pip when a Moonrise message arrives while the window is closed. If Pip is away, it follows Miso. It stays through restarts until you open Moonrise on this PC. The first update may show a star for an earlier message because previous versions did not track reads. Keep Miso running for new alerts. A mint up-arrow on the pets indicates a Miso update. The arrow on Camp’s settings gear indicates a Camp update. The brief meow moon works independently.

Messages use the paired room and stay out of Notes, room badges, the desktop menu and the AI conversation. The separate **AI chat** tab and **AI study chat** menu item open Miso’s study assistant. Shared tasks, stickers and room membership remain visible in Camp. Personal Notes never go into room sync or backups. See [privacy limits](SECURITY.md#focus-reminders-and-together).

<p align="center"><img src="docs/camp/miso-chat.png" width="47%" alt="Moonrise in dark mode with a reply, emojis and photo"> <img src="docs/camp/miso-chat-light.png" width="47%" alt="Moonrise in light mode"></p>
<p align="center"><img src="docs/camp/miso-gifs.png" width="47%" alt="Moonrise cat GIF picker"> <img src="docs/camp/miso-cats.png" width="47%" alt="Moonrise cat emoji and shortcuts"></p>

The color emoji artwork uses Twemoji (CC BY 4.0). The two meows adapt [Dan Crosby’s recording of Silas](https://commons.wikimedia.org/wiki/File:Meow.ogg) under [CC BY-SA 3.0](camp/companion/res/meow-LICENSE.txt).

In Miso 3.7.36, walking, toys and reactions share a clock that runs about 18% slower than in 3.7.35. The pets hold poses longer and take longer breaks between games. Each cat turns, blinks and swishes its tail independently. Hover to pause a walking group briefly and give a pet a pat.

Open **Miso-3.7.0.exe** from the latest Boss Trail Windows ZIP. Hide the study panel with the dash button. Miso, Pip and Mochi walk along the bottom of the primary display. They move up with the Windows taskbar when it appears and back down when it hides. A fixed taskbar stays below their paws. Click the cream thought cloud above Miso to reopen the panel. The cloud shows the name or current timer.

- Choose **Stay here** or check **Stay here · animate in place** under **Pet & phone**. Drag each pet to its own spot. Stopping a jump, slide or climb plants the pets immediately, even if you place them above the taskbar. They breathe, blink, groom, follow little butterflies and nap. The cats also knead and yawn. Hover near a front paw for a brief reach. Moving the pointer away lets the paw settle.
- Choose **Butterfly** while staying in place for a visitor at each pet’s spot. When roaming, the pets watch a shared butterfly and spring up a beat apart. **Head pats**, **Tricks** and **Nap** respect fixed positions.
- **Throw yarn**, **Play fight** and **Climb** resume roaming. Click the yarn to launch again or drag and release it to throw. The pets run after it and pass it between neighbours. Play partners take turns touching paws. A solo pet plays with yarn. The games keep your current selection of companions.
- **Climb** starts with a walk to the nearer side of the Windows work area. The pets turn onto the wall, walk up in single file, pause and come down into separate landing spots. In roaming mode you can also flick a pet toward a corner. A quick release carries momentum, while pausing before release lets you place it gently.
- Use **My cat → Micro** for a size 25% smaller than Mini in each dimension. The setting applies to all three pets. Pip and Mochi join by default. Use **Bring Pip along** or **Bring Mochi the focus coach along** to change the group. Tap for hearts, double-tap a cat for a huff or triple-tap for a paw swipe. Double-tap Mochi for focus settings.
- **Pause play during focus** suspends play during active timers. Paused timers allow play. A waiting partner note or a trip to Android still pauses play. Windows animation effects must be enabled for roaming.

On Windows and Android, open **Miso’s den → Butterfly** to watch Miso follow a visitor with their eyes. Turn on **Animate Miso and fireflies** in Camp appearance to see movement. The two roaming cats and bunny live on the Windows desktop.

## Miso’s focus forest

<p align="center"><img src="docs/camp/forest.png" alt="Miso’s Forest tab, the floating cat with a growing cherry tree, and the Send a leaf prompt" width="780"></p>

Right-click the floating cat on Windows and choose **Focus forest**. Pick Emerald, Sakura, Honey or Frost. Your tree grows through five stages as the timer runs. Pause and the tree waits. Finish the round to keep it. Ending a round early leaves your existing trees untouched.

| Timer | Where the round lives |
| --- | --- |
| On this PC | Miso works offline, even when Camp is closed. |
| Minehealth | Start when Miso shows the Minehealth badge to use Camp’s timer and optional phone sync. |
| Together | Invite a partner from Camp. Both people join the round before the shared timer starts. |

**Preview nudge** stays on your desktop. With reminders enabled, Miso hops after 30 seconds in a selected app and waits five minutes before nudging again. A study video can match too. You can turn reminders off at any time.

## A camp for two

[Configure a room](docs/camp/SYNC.md#together) to share a checklist, send stickers and run a study timer. Each person chooses whether to share a distraction signal for that round. The signal leaves out the app name, title and URL. **Send a leaf** makes the other cat react. Your own journal and health records stay outside the room.

### Send Miso to say it

<table>
<tr><td width="46%"><img alt="Miso's emote picker with Zoomies selected and a private preview" src="docs/camp/emotes.png" width="100%"></td>
<td valign="middle">

**17 playable emotes** · Give your partner a paw five after a tough problem, send a sleepy cat at bedtime, unleash the Zoomies or send a gentle meow. A meow rests for 10 minutes between sends. With Miso running on the receiving PC, the recorded meow plays and a pixel moon appears above Pip, or Miso if Pip is away.

1. Right-click Miso or Pip and choose **Send meow** for a direct meow. For stickers, open **Room → Stickers → Emotes**, **Miso’s den → More emotes** or right-click the floating cat and choose **Send emote**.
2. Choose a pose. The preview stays on your device.
3. Select **Send to room**. Tap the received sticker to replay it, or choose **Reply with an emote**.

</td></tr></table>

Emotes travel with encrypted notes. They remember your chosen coat, queue offline and respect mute and shared focus. Both people need the updated client to see animations. Older versions can decode the caption as a Morse note. Use Android 3.7.3 for the picker.

## One cat, two devices

Open **More → Miso’s den → Send to phone** on a paired PC. The floating desktop cat disappears. Open Camp on Android to receive Miso. When the phone acknowledges the trip, the PC shows where Miso landed.

**Send to PC** takes Miso home. **Call Miso here** asks the device holding Miso to start a return trip. An offline handoff waits for the next sync. [How travel and pairing work →](docs/camp/SYNC.md)

## Focus room

![A 90-minute timer by the lake with Miso and a new sprout](docs/camp/focus.png)

The personal timer defaults to **90 minutes of focus and 20 minutes of rest**. Pick 25, 45 or 60 minutes for a shorter session. The countdown survives a reload, and finishing a round logs the minutes without marking a scheduled task complete.

<details>
<summary><b>What else is in the inventory?</b></summary>

| Area | Tools |
| --- | --- |
| Health | Editable habits, water breaks, medication reminders, weekly check-ins and a symptom log |
| Alarms | Daily reminders in India Standard Time, Android snooze and Windows tray alerts |
| Study | A 22-day sample plan, self-check questions, Class XII board practice and a distraction log |
| Journal | Password-protected entries with optional photos |
| Workshop | Coding projects, robotics, career entries and creative ideas |
| Collection | Quest XP, streaks, achievements, three landscapes and five cat coats |

</details>

## Try Camp in a browser

This standalone project continues [Minehealth](https://github.com/Stormynubee/Minehealth). Minehealth for Windows is at **3.7.1** and Android is at **3.7.3** with Miso **3.7.0**. This repository contains source and a fictional schedule. The screenshots use demo data.

For a browser preview, use Node.js 22 and Python 3. Run these commands in a directory where you keep projects.

```sh
git clone https://github.com/Stormynubee/Minehealth-Camp.git
cd Minehealth-Camp/camp
npm ci
npm run build
python -m http.server 4173 --bind 127.0.0.1 --directory web
```

Open [localhost:4173](http://127.0.0.1:4173). Add a quest, reload and check that it stayed in your camp. The preview works without an account. Native alarms, the Windows tray and the floating pet need the [platform builds](docs/camp/BUILD.md).

> [!TIP]
> The repository ships with an example calendar and empty cloud settings. To start the sample on another date, run `node sample.cjs YYYY-MM-DD` before building. This regenerates `src/plan.json`, so save custom edits first.

## Choose where your records live

| Mode | When the PC is off | Setup |
| --- | --- | --- |
| Local only · default | The phone keeps working independently. | None |
| Private Wi-Fi | Changes wait on each device until they reconnect. | Pair with a Windows host on your home network. |
| Cloud | The phone can exchange changes with an available relay. | Configure your own Supabase project or HTTPS server. |

Camp encrypts sync snapshots before sending them. Keep an encrypted backup and store the password separately. The journal has its own password. See [privacy and security](SECURITY.md) before using real records.

## Around the repository

| Path | What lives here |
| --- | --- |
| [camp/src](camp/src) | Shared React UI, IndexedDB store, sync client and Miso handoff |
| [camp/windows](camp/windows) · [camp/android](camp/android) | Windows WebView2 host, Wi-Fi relay and Android alarm service |
| [camp/companion](camp/companion) | WPF desktop cat, focus forest, local reminders and portable planner |
| [camp/server](camp/server) | Optional SQLite relay, Docker configuration and Supabase schema |
| [camp/tests](camp/tests) | Browser, timer, Together, pairing and relay checks |

[Automated checks](https://github.com/Stormynubee/Minehealth-Camp/actions/workflows/camp.yml) · [Build and test](docs/camp/BUILD.md) · [Sync protocol](docs/camp/SYNC.md) · [Report a bug](https://github.com/Stormynubee/Minehealth-Camp/issues/new/choose) · [Release history](CHANGELOG.md)
