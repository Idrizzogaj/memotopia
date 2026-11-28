## 2026-10-22 — 90-second Challenge discussion (proposal, not approved implementation)
- Mattel/Radica Tetris Challenge manual: https://service.mattel.com/instruction_sheets/I1045.pdf — timed two-player points/lines competition; supports fixed-duration scoring precedent, not proof that90seconds is optimal.
- Nintendo Big Brain Academy manual: https://www.nintendo.com/eu/media/downloads/games_8/emanuals/nintendo_ds_21/Manual_NintendoDS_BigBrainAcademy_EN.pdf — timed cognitive activities/multiplayer and separate categories; game precedent, not clinical efficacy evidence.
- osu! developer wiki Performance points: https://osu.ppy.sh/wiki/en/Performance_points — speed, accuracy and difficulty contribute to performance; supports considering accuracy/difficulty alongside raw progress, not copying its formula.
Assessment:90-second rounds are promising for quick asynchronous duels, but memorisation and recall must both consume the same90seconds; equal content/order/settings within a match, game-specific correct progress, avoid rewarding random tapping. Consider reusing planned90-second Focus rules for Challenge to avoid conflicting variants. Specific scoring penalties/tie-breaks and game loops need user agreement/playtests. No claim that90seconds is empirically optimal. Nintendo Switch marketing page fetch502; use official DS manual instead. All three sources new for this discussion.

## 2026-10-24 — Live presence/invitations assessment (subsequently approved)
- IMY privacy by design/default: https://www.imy.se/verksamhet/dataskydd/det-har-galler-enligt-gdpr/inbyggt-dataskydd-och-dataskydd-som-standard/ — supports privacy-friendly defaults and minimizing disclosed activity data.
- Apple App Review1.2/5.1: https://developer.apple.com/app-store/review/guidelines/ — supports blocking/reporting/moderation and privacy safeguards for relevant social features.
- Google Play User Data: https://support.google.com/googleplay/android-developer/answer/10144311?hl=en — supports matching disclosures/retention/deletion to new actual data flows.
- Heroic Labs authoritative multiplayer: https://heroiclabs.com/docs/nakama/concepts/multiplayer/authoritative/ — first-party implementation precedent for server-owned state, join/leave and disconnect handling; no claim of universally optimal timing.
All four sources new relative to the preceding entry. See docs/LIVE-CHALLENGE-ASSESSMENT-20261024.md. User subsequently authorised implementation, then specified accepted friendships with separate friend visibility on by default and public visibility off. This is an approved product specification, not empirical evidence of a best default.

## 2026-10-24 — Friend consent and separate presence audiences
- [IMY: children's personal data](https://www.imy.se/verksamhet/dataskydd/det-har-galler-enligt-gdpr/introduktion-till-gdpr/personuppgifter/personuppgifter-om-barn/) (new): clear explanations, capacity to understand, and country/age consent requirements matter. A13+ label alone is not blanket consent approval.
- [Epic: Fortnite social privacy controls](https://www.epicgames.com/help/c-34254770/a11220579) (new): first-party precedent for user-facing presence and social privacy controls; no evidence that a particular default is best.
- Apple and Google sources above support blocking, disclosures and privacy controls. Together these are four independent organisations; IMY/Epic are new pages for this follow-up. No new game balance or scoring rule is proposed here.

## 2026-10-25 — Disconnects, give-up and late receipts
- Unity session lifecycle (new): https://docs.unity.com/en-us/mps-sdk/session-states — explicit connected/disconnected/deleted states.
- Photon recovery (new): https://doc.photonengine.com/realtime/v5/troubleshooting/analyzing-disconnects — distinguish transient disruption from terminal session loss; bounded rejoin.
- AWS idempotent APIs (new): https://aws.amazon.com/builders-library/making-retries-safe-with-idempotent-APIs/ — safe retries, late arrivals and atomic exactly-once effects.
These three independent primary sources support lifecycle recovery and receipt safety. Existing90second rounds and60second receipt grace remain; a previously indefinite one-ready-player wait now uses that same grace. No claim of empirically optimal timings. See docs/LIVE-RECOVERY-20261025.md.
# 2026-10-25 — app closure versus temporary interruption

- Unity lifecycle reference: https://docs.unity.cn/430/Documentation/ScriptReference/MonoBehaviour.OnApplicationQuit.html — iOS suspension does not reliably invoke quit; distinguishes suspension from explicit exit.
- Photon Fusion recovery documentation: https://doc.photonengine.com/fusion/v2/troubleshooting/analyzing-disconnects — bounded recoverable reconnect/rejoin, no assumption that every disconnection is final.
- AWS GameLift session states: https://docs.aws.amazon.com/gameliftservers/latest/apireference/API_PlayerSession.html — server-owned active/completed/timed-out states and bounded connection waits.

Three independent primary organisations. Unity lifecycle and AWS session reference are new compared with the earlier live-recovery search. These support explicit lifecycle/recovery states, not a proven optimal grace period or whole-match forfeiture. Whole-match Give up is an implementation judgement; real90second time during interruption, resume position, terminal disconnection loss and reaction rules were explicitly requested by the user.


## 2026-11-23 — Saga Chain/Flash order and automatic presentation (recommendation, not yet approved)

All three research sources below are new compared with the preceding relevant source-log entries and come from independent author teams. No general claim about what is common across games is made.

- Brunmair & Richter (2019), Similarity matters: A meta-analysis of interleaved learning and its moderators. Author-hosted accepted manuscript: https://www.uni-wuerzburg.de/fileadmin/06020400/2019/Brunmair_Richter_in_press__2019_META-ANALYSIS_OF_INTERLEAVED_LEARNING.pdf ; publication record: https://pubmed.ncbi.nlm.nih.gov/31556629/ . Across 59 studies, interleaving effects depend on task/material characteristics. Supports considering mixed practice while explicitly rejecting a blanket claim that alternating Chain and Flash improves memory. These studies do not test Memotopia, game enjoyment, retention or the proposed route.
- Rubinstein, Meyer & Evans (2001), Executive control of cognitive processes in task switching. https://pubmed.ncbi.nlm.nih.gov/11518143/ ; publisher full text: https://www.apa.org/pubs/journals/releases/xhp274763.pdf . Four experiments found switch-time costs that were moderated by rule complexity and task cues. Supports a clear game-name cue alongside the distinct colour before each Saga round. Does not establish a particular map order or transition duration as optimal.
- Takase et al. (2022), Processing time affects sequential memory performance beginning at the level of visual encoding. Original research: https://journals.plos.org/plosone/article?id=10.1371/journal.pone.0265719 . Faster presentation/shorter inter-stimulus intervals reduced sequential-memory performance in the tested directional-arrow tasks. Supports treating presentation timing as an independent difficulty variable. Does not identify the optimal timing for Flash pictures or establish equivalence between Flash and Chain levels.

Project-specific facts checked locally: Flash's ScaleAnimation has ShowImage at 0.1667 s, HideImage at 1.95 s and AnimationFinished at 2.5833 s. FlashManager automatically triggers the next random cell; it does not use Chain's NEXT study control. Actual playback includes Animator state transitions, so these event times are not a measured wall-clock guarantee. A uniform 90-second budget divided among ten pictures would allocate nine seconds per presentation step, including any transition/gap. At the other end, preserving the original playback and forcing a 52-second memorization cutoff could truncate the 25-picture sequence.

Design judgement proposed to Idriz: try one 40-stop route alternating Chain 1, Flash 1, Chain 2, Flash 2, etc. Keep the same neuron artwork, distinguish game identity with the requested colour plus its name, and preserve separate game/level progress. This offers an earlier change of presentation and avoids finishing Chain 20 before returning to Flash 1; expected enjoyment and difficulty still need playtesting. Do not claim research proves that this is the best order or improves general memory. Retain Flash's existing automatic presentation speed and show its entire sequence; reuse the approved Saga recall-time table, three hearts and shuffle rules. This would intentionally replace the shared memorization deadline for Flash with its native sequence duration and therefore requires Idriz's agreement. Do not silently apply a cutoff that hides unshown pictures. No gameplay implementation changed in this recommendation turn.

## 2026-11-23 — Five-game Saga prototype difficulty

User approved order: Chain, Flash, Pairs, Boxes, Says at level 1, then the same five at level 2, through level 20. This is now the requested implementation, replacing the provisional two-game route.

Three independent supporting sources (Nintendo and Microsoft are new relative to the preceding relevant search):
- Nintendo, Ask the Developer: Big Brain Academy (firsthand developer interview): https://www.nintendo.com/en-gb/News/2021/December/Ask-the-Developer-Vol-3-Big-Brain-Academy-Brain-vs-Brain-2087189.html . The developers describe reviewing each minigame's easiest tasks, starting with introductory content and tuning difficulty after observing players. Supports conservative, game-specific starts and playtesting; does not establish equivalent counts between Memotopia games.
- Microsoft XAG 108, Game difficulty options: https://learn.microsoft.com/en-us/xbox/accessibility/xbox-accessibility-guidelines/108 . Difficulty arises from player abilities and separate gameplay barriers; assess core mechanics independently. Supports separate counts and preserving each game's controls rather than treating one count as universally fair. This is design guidance, not evidence that our selected values are optimal. This change does not add a new accessibility settings flow.
- Takase et al. (2022), original research: https://journals.plos.org/plosone/article?id=10.1371/journal.pone.0265719 . Presentation timing changes sequential-memory demands in the tested tasks. Supports retaining the approved automatic playback for Flash/Says independently of recall budgets. Does not demonstrate broad cognitive benefits or prescribe exact durations.

Prototype judgement communicated to Idriz: preserve the approved Chain/Flash schedule. Pairs starts with 4 learned pairs and uses 4/6/8/10 pairs across the four five-level groups. Boxes starts at 2 placements and reuses its existing per-level layout/count curve (up to 22). Says starts at 3 signals and rises to 12 (3 + floor((level-1)/2)), using its native ten-key playback/input. All use three hearts and the shared recall-time table. Pairs and Boxes retain study/recall controls; Flash and Says show the whole automatic sequence before recall. Keep the original location targets in Boxes and the key layout in Says stable; the previously approved recall shuffles apply to Chain/Flash. These values are starting points for playtesting, not tested cross-game balance. The user explicitly requested reasonable difficulty and reintroduced Pairs, superseding the original exclusion.

## 2026-11-23 — Separate Memotopia Zaga app and proposed SEK 39 unlock (discussion only)

Idriz asked whether Saga could be a separate app with 20 free stops and 80 more for approximately SEK 39. No separate app, app identity, purchase product or paywall is authorised by that question alone. Assessment: a coherent progression can support a distinct product proposition, but validate the play experience and willingness to pay before splitting maintenance and marketing across two apps. Twenty route stops contain all five games at local levels 1-4. Exact price and free-content boundary are design/business judgements, not market-validated optima.

Primary sources checked (new relative to the preceding balance research):
- Apple App Review Guidelines 3.1.1 and 4.3: https://developer.apple.com/app-store/review/guidelines/ . Digital level unlocks use in-app purchasing under the standard store model; restorable purchases need restoration. A near-duplicate app can raise review concerns; distinguish the actual experience, not just the title. Does not imply this particular app would be accepted or rejected.
- Google Play service fees: https://support.google.com/googleplay/android-developer/answer/112622 and current billing change notice https://developer.android.com/blog/posts/expanded-billing-choice-and-lower-fees-on-google-play . Fees depend on programme/region and the applicable current terms; do not assert one universal 15% Android rate. No account-specific eligibility or fee programme was checked.
- Skatteverket, electronic services and normal 25% VAT: https://www4.skatteverket.se/rattsligvagledning/edition/2026.12/409182.html . Gross consumer price is not developer proceeds; no account-specific net revenue estimate is asserted.

No new memory-efficacy claims or measured conversion/retention results are implied. Original design research above remains the basis for the gameplay discussion.

## 2026-11-23: Saga map ambient electricity and background

- Approved user requests: original glossy neurons (flat variant explicitly rejected), continuous upward 1-100 map in five 20-stop sections, completed/current cells colored and future cells grey, automatic post-victory return plus electrical next-cell reveal, spontaneous small vibrations/discharges, Statistics below Videos/Tips.
- Apple Human Interface Guidelines, Motion (new): https://developer.apple.com/design/human-interface-guidelines/motion — purposeful, brief feedback and optional/cancellable movement. Supports a short unlock transition and a motion toggle, not a claim that random motion improves memory.
- Microsoft Xbox Accessibility Guideline 117 (new): https://learn.microsoft.com/en-us/xbox/accessibility/xbox-accessibility-guidelines/117 — moving UI backgrounds/visual distractions should be stoppable. Supports the map's persistent Motion On/Off setting.
- W3C WCAG 2.1 Understanding SC 2.3.1 (new): https://www.w3.org/WAI/WCAG21/Understanding/three-flashes-or-below-threshold — limit flashing intensity/area/frequency. Implementation uses tiny travelling cyan pulses with no full-screen flash or luminance strobe. This is design guidance, not a formal photosensitivity compliance test.
- Own visual judgment: a pale turquoise/lavender field with faint static neural lines fits the app palette. Guidelines do not establish that this background or timing is universally best, and no empirical memory benefit is claimed.

## 2026-11-23: proposed Focus block after memory boss (not yet approved)

- Proposal: six memory games +memory boss, then four existing Focus games +Focus boss, twelve stops per tier /240 if repeated20times. Focus needs explicit score/completion goals; its current90second score-attack completion is not a sufficient boss sub-task definition. No Focus route changes implemented yet.
- Rubinstein/Meyer/Evans2001 (reused), primary experiment: https://www.apa.org/pubs/journals/releases/xhp274763.pdf — switching costs depend on rules and are reduced by cues; supports a clear Memory->Focus transition.
- Brunmair/Richter2019 (reused), primary meta-analysis: https://pubmed.ncbi.nlm.nih.gov/31556629/ — interleaving benefits vary with materials/tasks; does not establish a general cognitive-training benefit for this app.
- Michael Booth/Valve2009, The AI Systems of Left4Dead (NEW): https://steamcdn-a.akamaihd.net/apps/valve/2009/ai_systems_of_l4d_mike_booth.pdf — first-party example of peaks and valleys in intensity. Using a gentler first Focus task after a boss is an inference across genres, not an experimentally established Memotopia balance rule.
- Own judgment: coherent blocks make modes readable while offering variety. Actual score targets and total boss time must be tested. Existing Focus rules/Training records remain untouched.

## 2026-11-23: late boss time and Focus tier grouping

- Late boss proposal (not yet applied):90seconds for tiers1-15,120for16-20. Exact thresholds are agent judgment to be playtested independently for memory and Focus, not a research-proven optimum. Current approved implementation still starts with90seconds throughout.
- Sweetser/Wyeth2005, GameFlow (NEW): https://doi.org/10.1145/1077246.1077253 — clear goals and challenge matched to skill; limited evaluation context, not proof of our timings.
- Microsoft XAG108 (reused): https://learn.microsoft.com/en-us/xbox/accessibility/xbox-accessibility-guidelines/108 — supports tuning difficulty components independently.
- Valve/Booth2009 (reused): https://steamcdn-a.akamaihd.net/apps/valve/2009/ai_systems_of_l4d_mike_booth.pdf — developer example of pacing intensity, not direct evidence for a memory app.
- Grouping recommendation1 was explicitly accepted via annotation51453439-3ae4-480d-8b03-7592c4c77b13: four groups of FIVE levels across all Focus games, matching existing memory/time tiers.
- Apple HIG Design principles (NEW for grouping): https://developer.apple.com/design/human-interface-guidelines/design-principles/ — familiar and consistent patterns. Together with GameFlow clear goals and Rubinstein/Meyer/Evans2001 task-cue findings https://www.apa.org/pubs/journals/releases/xhp274763.pdf, this supports the consistency rationale. None establishes that four groups universally outperform five.

## 2026-11-27: Boss intermissions and synaptic block gates

User-approved implementation: add10seconds to every Focus Pairs tier; pause the boss clock between successful sub-games; randomized congratulations, next-game cue and GO; final You won; larger boss cells and smaller ordinary cells; a synapse discharge between blocks; Memory1/Focus1/Memory2/Focus2 headings. These timings/mechanics are Idriz's requested specification, not an empirical optimum.

Three independent primary guidance sources were checked; all three specific pages are new relative to the preceding relevant search:
- Apple HIG Feedback: https://developer.apple.com/design/human-interface-guidelines/feedback/ (accessible Markdown: https://developer.apple.com/design/human-interface-guidelines/feedback.md). Supports explicit completion feedback and showing what happens next; cautions against excessive unrelated alerts. Applied as an in-boss card, not an OS alert.
- Microsoft XAG103: https://learn.microsoft.com/en-us/xbox/accessibility/xbox-accessibility-guidelines/103 . Supports symbols/shapes plus readable text rather than color alone. Bosses retain a native star and BOSS caption, and blocks have explicit Memory/Focus headings. This is design guidance, not a claim of complete accessibility conformance.
- W3C Understanding WCAG2.2 SC2.3.3: https://www.w3.org/WAI/WCAG22/Understanding/animation-from-interactions.html . Supports disabling nonessential interaction motion. Applied by reusing Saga's existing Motion Off for card movement and synaptic discharge; the paused card/GO and actual level unlock still work without animation. The source is web guidance used as a design rationale, not a formal native-app compliance assertion.

Own implementation choices: short0.28second card reveal, private cosmetic praise RNG without immediate repeats, local scale of original painted cells, pastel/native UI, and a bounded1.8second boss-unlock sequence. None is claimed universally best or human-balanced. Existing training records, goals, boss hearts and approved active-play budgets are preserved. Gameplay task switching is clearly cued before resuming; no new cognitive-benefit claim is made. See docs/SAGA-SYNAPSE-ASSET-20261127.md for built-in tool prompt provenance.


## 2026-11-28: Saga result control and visual consistency

Approved specification: slightly smaller boss cells; keep results until the player presses MAP; correct global Saga result numbers; remove the old painted axon visible behind the new synapses; connect every 20-stop section with myelin from the original artwork. The user subsequently changed Saga Pairs to unlimited mismatches, five pairs at tiers1-5, then one additional pair per tier6-20, with total budgets30/30/45/60seconds across the four five-tier groups. Those balance values are user specifications, not research-derived optima.

Three independent primary guidance sources were checked. Apple Icons and NN/g's heuristic page are new relative to the preceding relevant search:
- Apple HIG Icons: https://developer.apple.com/design/human-interface-guidelines/icons (Markdown https://developer.apple.com/design/human-interface-guidelines/icons.md). Consistent detail, visual weight and clearly understood meaning support reusing the same artwork rather than mixing new illustration styles. They do not prescribe the chosen boss scale.
- Microsoft XAG103, Additional channels for visual and audio cues: https://learn.microsoft.com/en-us/xbox/accessibility/xbox-accessibility-guidelines/103 . Supports keeping a readable BOSS label alongside size/color differences. The map's decorative star only duplicated that marker; result stars still represent earned results. This is guidance, not an accessibility certification.
- Jakob Nielsen/NN/g, Ten Usability Heuristics: https://www.nngroup.com/articles/ten-usability-heuristics/ . User control, consistency and removing competing nonessential visuals support the requested explicit MAP action and simplifying the boss marker. These are broad design heuristics, not evidence for a particular Memotopia animation duration.

Own implementation judgment: boss artwork scale1.4to1.2 while preserving its larger touch target; remove the redundant map star; retain native result stars, original neuron texture and synapse sprite; extract myelin sleeves from that same map texture for the section connections. The user controls how long the victory screen remains visible. No empirical memory, difficulty, retention or frame-rate benefit is claimed.


## 2026-11-28: Flashing Pairs and SORT in Training

Approved specification: Flashing Pairs uses two identical pictures per pair and preserves their memorized locations in recall. Level1has2pairs/3study seconds, adding one pair and one second per level, ending at21pairs/22seconds on level20; recall is60seconds. It remains outside Saga. SORT gets its own Training entry with20levels from5pictures/10seconds to25pictures/35seconds, always60seconds recall and3ordinary hearts. Idriz explicitly chose adapting the intermediate curve to those endpoints rather than the mathematically conflicting+1/+1endpoint. Integer linear interpolation is an implementation choice within that approval, not an empirically optimal difficulty curve. After initially approving local-only experiments, Idriz subsequently requested badges, Memory Athlete, statistics and XP for both games. Use existing app rewards and server calculations, without fabricated historical attempts.

Classification judgment: Memory/Training fits the explicit study-then-recall task. Attention also contributes; Memory versus Focus is an app navigation choice, not a claim of scientifically exclusive cognitive categories or transferable brain-training benefits.

Three independent relevant sources are new relative to the preceding visual-consistency search:
- Cambridge Cognition, Paired Associates Learning: https://cambridgecognition.com/paired-associates-learning-pal/ . First-party task description identifies visual memory and new learning. Its indexed description was available; the full page fetch returned a browser verification challenge. This supports the task-family comparison, not an exact equivalence with our game.
- Luck and Vogel1997, original visual working-memory experiments: https://www.nature.com/articles/36846 . Author-hosted full text checked at https://awhvogellab.com/files/pdfs/luck_1997_capacity-features-conjuctions.pdf . Briefly presented visual arrays are retained across a delay for later testing. Their measured capacities/timings are specific to their experiment and do not justify our20level timings.
- Ricker, AuBuchon and Cowan2010, Working memory: https://memory.psych.missouri.edu/assets/doc/articles/2010/ricker-aubuchon-cowan-2010-working-memory.pdf . Research review by its authors, rather than a new experiment: retaining currently absent information is central to the working-memory account, with attention-related processes also involved. It supports the qualified classification, not a universal best menu category.

The boss star removal and minimum2second victory read time are direct user requests. Saga results still wait indefinitely for explicit MAP/REPLAY after that minimum; no new automatic navigation is introduced.
