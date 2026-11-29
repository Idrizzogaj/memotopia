# Flashing Pairs normal pictures and retained matches — 2026-11-29

Idriz requested normal-size pictures and found pairs remaining visible.

The early boards previously enlarged cards to fill the grid. `SagaPairsBoard.FitAll` now caps the cell side at the exact original Pairs prefab's native cell size and centers the grid horizontally. Dense later boards can still shrink to keep all memorization pictures visible. Study/recall positions and aspect ratios remain identical.

An optional `keepMatchedVisible` board policy is enabled only by Flashing Pairs in Training. Correct pairs stay face-up in their existing slots; both buttons remain non-interactable, so they cannot score twice or spend hearts. A mismatch still flips back after the existing delay. Ordinary Saga Pairs keeps its prior hiding behavior. No timing, level curve, heart, reward, progress-storage, statistics or server change.

Validation passed: legacy-symbol C# compilation; Unity2022 editor compilation; all20picture counts on phone/tablet fit inside the viewport without enlarging cards; a matched pair stays visible and cannot be replayed; mismatch/input guards and Saga default behavior remain valid. Full TrainingMemoryValidation also passed for both games, including timers, pause, results, owner isolation, statistics, badges, Athlete and outbox/server readiness. Phone/tablet captures were inspected.

This patch is **not yet built or installed on the iPhone**. The currently installed phone is still2.2.0/2026112704. Ask Idriz “Ska jag bygga?” before the next test build. Keep marketing version2.2.0 and use only the minimal next counter2026112705 if approved. A future phone candidate must combine the clean66f0f97 branch with this scoped UI patch, excluding deferred push; do not build the broader Saga HEAD by accident. Preserve the verified signed2704 backup before any generated-build cleanup.
