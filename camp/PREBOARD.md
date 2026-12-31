# Private pre-board import

Camp keeps the study pack in the existing personal schedule. The supplied calendar, questions, diagrams, tracker and paper files stay outside the repository and update bundles.

## Using the pack

- In Miso on Windows, open **Focus → Day plan → Load private PCM schedule** and choose `lecture-plan.json`. Confirm the dates with the source plan before replacing a timetable. Miso keeps a timestamped backup of the previous local file. Open Minehealth to receive the same schedule. If it was already running and the schedule has not changed, restart Minehealth.
- In Camp on mobile or web, use **Focus → Schedule → Load study plan** to import the same JSON directly. A paired Camp device receives it through personal sync. Use one import per paired group. The native Miso reader loads the local Windows file independently.
- Open **PCM 300** from the schedule or the Boards question bank. The live card shows the IST window, current step, assigned problems and the separate optional list. Practice on paper, choose confidence, check the worked solution, then record marks, time and a correction. Miso opens that question in Camp for scoring. The mock marking window records the score, blank marks and repairs. Set the maximum to the actual marks available on a shortened paper.
- Camp saves block ticks, mock results and independent question attempts through personal sync. Miso and standalone exports retain their existing local completion and transfer behavior. Moonrise is independent of this plan. An import leaves personal timers alone.
- Open the generated **Miso-Pocket.html** or **Focusdesk.html** in a browser for offline study. Extract the entire directory first so local PDF links work. The portable pages keep local ticks and support their existing return or export files. Scored question history lives in Camp.
- The official links in Camp and Miso require a connection. The accompanying folder includes the original PDFs, tracker, worked HTML, practice books and mock archives. Use the school notice to verify curriculum, reporting time and English course. School times in the plan are provisional.

## Daily pacing

In Camp, open **PCM 300 → Today in order**. This view follows the current IST day and saved block order, including timetable edits. The active time is the sum of planned study minutes, including mocks and marking. Completion ticks and question attempts are separate. Only essential questions appear in this list. Optional exercises remain on the block and all questions remain searchable.

A private pack can link a diagnostic to a specific study block using the starter’s optional `blockId`. Camp and newly generated offline readers use this link even when diagnostics fall on different days. Older packs keep the original optics and split-session rules. In native Miso all three diagnostics remain available in **PCM 300 → Study methods and diagnostics**. Steps marked `practice: true` give Camp the combined time for attempts and corrections. Other blocks use the existing phase estimate.

A routine named Meditation offers a five-minute quiet session. Scheduled lunch and recovery breaks can offer NSDR or yoga nidra. Starting quiet time is optional and the proposed length respects the time left in the block.

## Boss Trail

Open **Boards → Boss trail**, or use **Boss trail** on Miso’s Focus page with Camp running. **Quick** uses the existing multiple-choice deck. **PCM 300** appears with a private pack. It starts with today’s assigned questions when available, with essentials ahead of extras among unattempted cards. Choose **Full bank** or **Retry mistakes** and narrow the subject, chapter or priority as needed.

Choose a power, work on paper, choose confidence, then reveal the original answer. This locks the power and confidence on paired devices. Self-mark in half marks and save. Only independent full marks deal damage. Guessed, assisted and incomplete work enters retry. A short set can finish early. Continue into the full bank of the same subject to keep fighting without repeating a card, or return to the map. Attempts count in the PCM history. Defeating a stage for the first time earns 50 XP, with separate medals for three consecutive solves, a perfect win and a PCM win.

Update both Camp clients before passing a PCM battle between devices. A paired device needs the same personal plan to display the question. Focus timers and Moonrise run independently.

## Base camp

The Water card stays beside Next alarm during a lesson. Tap the bottle or **+** to log a glass, **−** to undo the latest glass, and the count to open Health and inspect today’s log in IST. The **Creative** shortcut opens Creative desk.

## Rebuilding locally

The converter targets the supplied Class XII tracker and worked-book layouts. It uses Python with openpyxl and PyMuPDF, plus Node.js for the existing portable templates. Run from the repository root with the original folders and a fresh private output directory.

```sh
python3 camp/preboard.py "$PLAN_FOLDER" "$BANK_FOLDER" artifacts/Preboard
cd camp
npm run build
python3 -B check.py
```

Append `--start-0930` to the converter command to start study and mock days at 09:30 IST. Use a fresh folder and set `PCM_PLAN` to the resulting JSON for tests. This keeps exam days, travel, sleep, block IDs and assignments intact. On study days the first two blocks run until 13:50 with a 20-minute break. Mock days use 09:30–12:30 for writing and 12:50–13:50 for marking. After lunch, blocks start at 14:30 and 16:50. The final block runs 19:30–21:00, followed by 20 minutes of retrieval, a buffer and wind-down before 22:00. The PDF and workbook are unchanged references.

The converter checks reciprocal anchors, combined PDF question and answer page numbers, subject, chapter, topic, marks, assignment rows, mock files and continuity. It preserves batch-specific assertion–reason choices, converts seven source SVGs to offline PNGs and renders HTML as plain text. Superscripts and subscripts in HTML use `^(...)` and `_(...)`. The original books retain the typesetting.

The tracker determines the 41 essential, 45 optional and 214 deferred questions. Optional work can replace repetition. Deferred items remain searchable outside the schedule. A missed item can surface in its suggested retry window, with at most two losses shown. These suggestions use the existing recall time. The plan splits the overnight sleep row at midnight for Camp's civil-day clock.

The existing 68 quick, 90 written and 40 guided questions retain their IDs. A comparison after stripping punctuation, spaces and case found no identical prompts. Related numerical variants, short recall and guided marking remain useful in their original practice modes. Imported attempt IDs use the `PB-` prefix to keep the two Maths numbering systems separate.

## Verification

The web integration and paired-device tests read the ignored private file from `artifacts/Preboard/lecture-plan.json`, or from `PCM_PLAN`. Without the file those private checks are skipped. For native coverage, copy the file to `qa/lecture-plan.json` **in an isolated Windows build directory** before running the Miso self-test. The native test visits every interval and constructs every reader view. Keep private fixtures out of release staging.

## Changing the timetable

Open **Adjust schedule** on the current lesson, **Focus → Schedule → Edit timetable**, or **Edit timetable in Camp** on Miso’s Day plan. On Windows, keep Camp running for Miso to receive phone edits through personal sync. Times are in IST. Editing uses local scheduling rules and works without an AI connection.

- **Edit block** changes the start, end, length, name, task, reference, priority or pin. Choose **Now** to start late. Move a block to another date, or use Earlier and Later to trade places with a neighbour. Those actions operate on the saved block. Subject changes are restricted where the subject is linked to an assignment or paper.
- **Add block** inserts study or personal time. Choose an unused date to start another day. Inserting inside a lesson splits it. The continuation keeps the original progress ID, question assignments and retries. A timed mock and marking window cannot be split. The editor keeps at least one block per day and protects linked blocks from deletion.
- **Day start** changes the first study time on one date or on that date and subsequent study days. It skips exam days. Change an individual protected time explicitly with **Unlock** after checking the school notice.
- **Preview changes** shows affected blocks and pacing before **Save timetable**. Gaps and unpinned free time or buffers absorb delays first. Earlier neighbours can move to make room. Automatic shifts stop at pins, travel, exams, sleep and midnight. To fit a crowded day, opt into shorter study blocks. The editor preserves KEEP blocks, timed papers, marking, split sessions and meals during automatic shortening. Each eligible block keeps at least half its current length and at least 25 minutes. Shorter blocks keep their full length. Check the preview for any change to completed work.
- Timed steps scale with the block. Use **Study steps** to edit step names or allocate minutes explicitly. The total must equal the block length. Printed guides, source PDFs and previously exported offline copies retain their earlier times. The live schedule controls the current lesson, Miso’s plan and scheduled practice. Independent timers, alarms, Moonrise and marks are separate.

**Undo edit** restores up to five consecutive edits on the editing device, including after a restart. A new import or another device’s edit starts a separate history. A stale open editor refuses to overwrite a received update. As with other schedule changes, personal sync treats the whole calendar as one record. Let devices sync before editing on another device, especially after offline use.

Windows Camp writes an atomic local copy for Miso tied to the source file version. Importing a new private file supersedes the copy. The original file remains intact. No private calendars or undo records belong in the release. Use the original import as the optional PCM test fixture. Miso’s isolated self-test checks live reload, invalid copies and source changes.
