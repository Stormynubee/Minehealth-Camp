# Private pre-board import

Camp keeps the study pack in the existing personal schedule. The supplied calendar, questions, diagrams, tracker and paper files stay outside the repository and update bundles.

## Using the pack

- In Miso on Windows, open **Focus → Day plan → Load private PCM schedule** and choose `lecture-plan.json`. Confirm the dates with the source plan before replacing a timetable. Miso keeps a timestamped backup of the previous local file. Open Minehealth to receive the same schedule. If it was already running and the schedule has not changed, restart Minehealth.
- In Camp on mobile or web, use **Focus → Schedule → Load study plan** to import the same JSON directly. A paired Camp device receives it through personal sync. Use one import per paired group. The native Miso reader loads the local Windows file independently.
- Open **PCM 300** from the schedule or the Boards question bank. The live card shows the IST window, current step, assigned problems and the separate optional list. Practice on paper, choose confidence, check the worked solution, then record marks, time and a correction. Miso opens that question in Camp for scoring. The mock marking window records the score, blank marks and repairs. Set the maximum to the actual marks available on a shortened paper.
- Camp saves block ticks, mock results and independent question attempts through personal sync. Miso and standalone exports retain their existing local completion and transfer behavior. Moonrise is independent of this plan. An import leaves personal timers alone.
- Open the generated **Miso-Pocket.html** or **Focusdesk.html** in a browser for offline study. Extract the entire directory first so local PDF links work. The portable pages keep local ticks and support their existing return or export files. Scored question history lives in Camp.
- The official links in Camp and Miso require a connection. The accompanying folder includes the original PDFs, tracker, worked HTML, practice books and mock archives. Use the school notice to verify curriculum, reporting time and English course. School times in the plan are provisional.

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
