# Flashing Pairs normal pictures and retained matches — 2026-11-29

Idriz requested normal-size pictures and found pairs remaining visible.

The early boards previously enlarged cards to fill the grid. `SagaPairsBoard.FitAll` now caps the cell side at the exact original Pairs prefab's native cell size and centers the grid horizontally. Dense later boards can still shrink to keep all memorization pictures visible. Study/recall positions and aspect ratios remain identical.

An optional `keepMatchedVisible` board policy is enabled only by Flashing Pairs in Training. Correct pairs stay face-up in their existing slots; both buttons remain non-interactable, so they cannot score twice or spend hearts. A mismatch still flips back after the existing delay. Ordinary Saga Pairs keeps its prior hiding behavior. No timing, level curve, heart, reward, progress-storage, statistics or server change.

Validation passed: legacy-symbol C# compilation; Unity2022 editor compilation; all20picture counts on phone/tablet fit inside the viewport without enlarging cards; a matched pair stays visible and cannot be replayed; mismatch/input guards and Saga default behavior remain valid. Full TrainingMemoryValidation also passed for both games, including timers, pause, results, owner isolation, statistics, badges, Athlete and outbox/server readiness. Phone/tablet captures were inspected.

Delivery update 2026-11-30: included in the successfully compiled clean test build **2.2.0 / 2026112705**, together with the minimal start-screen patch. Owner signing and phone installation are pending; 2704 remains the last verified installed phone build. The owner explicitly approved this build. See [SAGA-INSTALL-20261130.md](SAGA-INSTALL-20261130.md) for proof, source identity and the finish command. Deferred push is excluded; signed 2704 remains backed up.
