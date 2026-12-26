# No Shorts for Chrome and Edge

The Windows ZIP already includes a complete Shorts-Guard folder. For a source checkout, copy `camp/web/boss.png` into this folder first.

Open `chrome://extensions` or `edge://extensions`, enable Developer mode and choose **Load unpacked**. Select this folder. Reload YouTube tabs. Keep the folder in place while the filter is enabled. To stop it, switch off or remove the extension on the same page.

The content script runs on YouTube pages only. It hides Shorts shelves and redirects Shorts playback to a local study prompt. It sends no browsing data to Camp. The Android guard works separately.
