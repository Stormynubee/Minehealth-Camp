# PCM practice rounds

With a private PCM schedule loaded, open PCM → Practice rounds beneath the filters. The filters apply to all three tools. Choose a round that fits the scheduled study window.

- **Cold recall** presents up to five ready questions, oldest due first. Write the rule and solution before checking. [Karpicke & Roediger (2008)](https://doi.org/10.1126/science.1152408) found that repeated retrieval improved delayed recall in vocabulary learning.
- **Repair a mistake** groups ready misses, guesses and assisted attempts by the latest cause. Reuse short labels like “units”. Retry up to three, largest mark loss first. Compare the previous correction with the worked solution and update the cue. [Metcalfe (2017)](https://doi.org/10.1146/annurev-psych-010416-044022) reviews learning through errors followed by corrective feedback.
- **Mixed set** draws up to four ready or unseen problems, varying subjects and chapters when available. Identify the method without the topic heading. [Rohrer, Dedrick & Stershic (2015)](https://doi.org/10.1037/edu0000001) studied interleaving in mathematics. Extending it across PCM and the round sizes here are design choices, not tested CBSE prescriptions.

Each save uses the usual attempt history and retry schedule. Ending or leaving a round discards its position and unsaved work. The score covers this round only.

From camp, run `node tests/pcm_rounds.mjs` and `node tests/pcm_paper.mjs`.
