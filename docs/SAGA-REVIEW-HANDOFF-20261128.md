> Current delivery status 2026-11-30: **2.2.0 / 2026112705 compiled successfully; owner signing and phone installation are still pending.** It contains the normal-size, retained Flashing Pairs pictures and minimal SORT/Flashing Pairs start screens. The last verified installed phone build is 2704. See [SAGA-INSTALL-20261130.md](SAGA-INSTALL-20261130.md). Earlier delivery entries below are historical.

> Current delivery status2026-11-29: **2.2.0/2026112704 is installed, its exact version verified on the owner iPhone, and launch succeeded.** After the owner confirmed a phone reboot/unlock, the signed-app transfer completed in7.664seconds. The Challenge server is active and verified. Earlier failed/pending entries below are historical; a real two-phone Live match remains to be tested by the owner.

> Update2026-11-28: new Flashing Pairs and SORT Training games, two-second Saga result input protection, badges/statistics/XP integration and current server/build limits: see [TRAINING-MEMORY-20261128.md](TRAINING-MEMORY-20261128.md). The former Flashing Pairs draft is now implemented; backend activation still awaits separate approval.

# Överlämning: oberoende review av Memotopia Saga

Repo: https://github.com/Idrizzogaj/memotopia, branch `codex/saga`.

Idriz vill ha en kritisk genomgång och eventuella förbättringar, främst i Saga och dess grafiska enhetlighet. Utgå från faktisk kod och verifierbara fel; denna överlämning är inte ett påstående om att implementationen är optimal.

## Börja här

1. Fetcha `origin` i `C:\Users\IdrZog_MEM\GitProjects\memotopia-sprint`. Utgå från `codex/saga`, läs `AGENTS.md`, sedan `docs/HANDOFF-20261105.md`, avsnitt **Update 2026-11-21**, och denna fil. `docs/SAGA-HANDOFF.md` är den kronologiska historiken; senaste avsnitt gäller vid motsägelser.
2. Gör först en oberoende review av hela Saga-flödet, inte enbart senaste diffen. Rapportera konkreta fynd med prioritet, fil/rad, reproduktion och konsekvens. Skilj konstaterade fel från grafisk bedömning, balansfrågor och oprövade hypoteser.
3. För kodändringar: använd en egen `codex/`-branch från aktuell Saga-kod, håll förbättringarna begränsade och verifiera relevanta beteenden. Skriv inte över andras arbete eller branches. Be Idriz **Ska jag bygga?** före ett nytt telefonbygge. En installationsretry av samma signerade app kräver inget nytt bygge.

Svara Idriz på svenska, kort och högst tre steg åt gången. Kod på engelska. Var saklig och kritisk; instäm inte för att vara till lags. Nya förslag om spelmekanik, styrning, balans eller spelupplevelse kräver minst tre oberoende relevanta källor, minst en ny jämfört med senaste relevanta sökningen. Föredra primärkällor och dokumentera i `GAME-DESIGN-SOURCES.md`. Att implementera en redan godkänd regel kräver inte en ny designomröstning.

## Exakt kod- och byggstatus

- Senaste runtimeändringen är **ecf4466fa08f7ad6d53bfeadc2756b415287d3c4** (`Refine Saga map, result control and Pairs rules`). Senare commits före denna överlämning är dokumentation. `f14b529` innehåller föregående bossövergångar/synapskarta; granska även tidigare Saga-kod.
- iOS-testet är **2.2.0**, byggnummer **2026112702**, från ecf4466. Faktisk Unity **2019.3.12f1**-export och Xcode Release-kompilering lyckades. Idriz signerade lokalt; deep/strict codesign och integritetsmanifest är verifierade. Ingen butikspublicering har skett.
- Versionssäkerhet: `CFBundleShortVersionString` ska vara **2.2.0**, aldrig ett datum. Den befintliga datumliknande räknaren är separat `CFBundleVersion`. Höj minimalt vid ett senare godkänt bygge, inte automatiskt till dagens datum. Ändra aldrig ett pågående ägarstartat bygge.
- Git-default: `ResetOnNewTestBuild=false`. Endast den isolerade Mac-testkopian har `true`. Där nollställs **bara aktuell ägares Saga-resultat en gång per nytt Application.buildGUID**, vid första Saga-inträdet. Training, Focus-statistik, badges, övriga konton och inställningar ska bevaras. Använd aldrig `PlayerPrefs.DeleteAll`.
- Telefoninstallationens senaste utfall uppdateras längst ned före överlämningen. Ett äldre terminalmeddelande om **2701** är inte bevis för att 2702 installerats. Kontrollera exakt bundle/version med Apples CLI efter installation.

## Godkänd struktur och regler

Saga har **240 globala stopp**, tolv per lokal nivå/tier, upprepat för tier 1–20:

`Chain → Flash → Pairs → Boxes → Says → SORT → minnesboss → Focus Pairs → Focus Boxes → Focus Flash → Focus Chain → fokusboss`.

Globalt kartnummer och lokal spelnivå är olika begrepp. Resultatet ska visa exempelvis **SAGA LEVEL 4**, inte BOXES LEVEL 1. Kartan rullar uppåt i tolv sektioner om tjugo stopp. Alla stopp är klickbara i utvecklingstestet (`DevelopmentAllLevelsOpen=true`), samtidigt som bara klarade/aktuella celler färgläggs. Framtida grå celler som ändå är klickbara är därför avsiktligt i testet.

Progress är lokal och kontobunden, separat från Training/Focus/server. Saga ger inga nya servernycklar, XP eller badges. Betalväggen är **inte bestämd**; skapa inga köp-/LIFETIME-antaganden.

Vanliga minnesbanor har tre hjärtan, fokusbanor fem; varje bana börjar fullt. I bossen delas samma tre/fem genom alla delspel. **Undantag: Saga Pairs förlorar inga hjärtan för fel par**, även i bossen.

Gemensam tidtabell för Chain/Flash/Boxes, lokal nivå 1–20:

`90,88,86,84,80 | 80,78,76,74,72 | 70,68,66,64,62 | 60,58,56,54,52` sekunder.

| Minnesdel | Antal och tidsprincip |
| --- | --- |
| Chain | 10/15/20/25 bilder i grupper om fem nivåer. Separat memoreringstid och recalltid enligt tidtabellen. |
| Flash | 7/12/20/30 bilder i grupper om fem. Vanlig native automatisk uppspelning, full sekvens; endast recall räknas ned enligt tabellen. |
| Pairs | Nivå 1–5: fem par. Nivå 6–20: lika många par som nivån. Gemensam memorering+recall: 30 s på 1–10, 45 s på 11–15, 60 s på 16–20. Inga felhjärtan. |
| Boxes | 5/10/15/20 bilder i grupper om fem. Separata tidsdelar enligt tabellen; native bräden/tray och drag-and-drop. |
| Says | Befintligt native spel/uppspelning; Saga-sekvens `3+(tier-1)/2` med heltalsdivision. Se implementationen för uppspelning och recall. |
| SORT | 5/10/15/20 bilder i grupper om fem. Studie: `10,9,8,7,5 | 20,19,18,17,15 | 25,24,23,22,20 | 30,28,26,24,20`. Recall 90 s. Samma bildgrid, omkastade identiteter; drag till upptagen ruta byter de två bilderna. Först DONE bedömer hela ordningen. Fel: ett hjärta/skakning, behåll lagd ordning. |

Chain/Flash: 0/1/2/upp till 3 tidsstyrda omblandningar i recall per femnivågrupp. På nivå 16–20: när sista tio bilderna återstår, blanda efter varje rätt svar och prioritera det framför eventuella återstående tidsstyrda blandningar. Fel svar blandar inte.

Fokus följer sin normala native svårighetskurva från nivå 1 under rundan. Saga-tier styr mål och tid. Rätt ger +1, fel −1 och ett hjärta; fem fel avslutar. Poängmålen följer **fyra grupper om fem nivåer**, inte äldre förslag om fem grupper om fyra:

| Fokus | Mål 1–5 / 6–10 / 11–15 / 16–20 |
| --- | --- |
| Pairs | 10 / 15 / 20 / 30 |
| Boxes | 20 / 30 / 40 / 60 |
| Flash | 10 / 20 / 30 / 50 |
| Chain | 30 / 50 / 70 / 100 |

Fokus Boxes/Flash/Chain-tider: `20,19,18,17,15 | 30,29,28,27,25 | 40,39,38,37,35 | 60,58,56,54,50`.
Fokus Pairs har godkänt +10 s efter tidigare första-gruppsundantag: `30,30,30,30,30 | 40,39,38,37,35 | 50,49,48,47,45 | 70,68,66,64,60`.

Bossar spelar föregående sex/fyra spels tier i slumpad ordning och visar fyllda spelikoner efter varje klarat delspel. **Första minnesbossen 120 s**, senare minnesbossar och alla fokusbossar **90 s gemensamt**. Klockan pausas mellan delspel och under bräd-/resursladdning; samma återstående budget återupptas först vid GO. Barnets synliga klocka ska matcha bossens från första bildrutan. Global `Time.timeScale` används inte för detta.

## Senaste implementation och lämpliga reviewpunkter

- **Resultat:** tidigare automatiska återgången kunde blinka förbi. Alla Saga-resultat återanvänder native grafik men har gemensam global titel, `You won!`, stjärnor och alltid fungerande MAP/REPLAY. Vinst ligger nu kvar tills spelaren väljer. MAP registrerar destinationen före barnets Close, därefter rullning/upplåsning; REPLAY får inte utlösa en gammal vinstkorutin. Menykontrollern ligger utanför Canvas: hitta inte resultat/Canvas via fel förälder igen.
- **Bossövergång:** slumpat beröm utan direkt upprepning, tydligt nästa spel, pausad klocka och GO. Dubbelt GO får inte hoppa över spel. Hjärtförlust följer hela bossen. Stängning, kontobyte och reducerad rörelse ska avbryta/städa effekter säkert.
- **Grafik:** använd exakt godkända `MapUnnumbered`, `Map20`, `SynapseGate`, `Neuron` och native UI-komponenter. Idriz gick tillbaka till den ursprungliga glansiga teckningen efter ett plattare förslag. Rita inte om grafiken på eget initiativ. Bossens shaderstorlek är nu 1.2 (tidigare 1.4), vanliga celler .78; större boss-klickyta behålls. Dekorativ kartstjärna var bara en bossmarkör och är borttagen; BOSS-text och resultatstjärnor finns kvar.
- **Synapser:** den gamla nervtråden var målad i bakgrundstexturen och syntes genom den nya transparenta synapsen, särskilt 12–13/19–20. Lokala shader-masker tar bort den gamla tråden och skyddar cellkärnor/utskott; kurvade förbindelser behöver annan bredd. Granska kanter, maskning och läsbarhet på riktig telefon, inte bara editorbilder.
- **Sidförbindelser:** elva bounded myelinmesh mellan 20–21, 40–41 … 220–221. UV hämtas från en befintlig myelinskida i originaltexturen. Samma kurva placerar gränssynaps/puls. Kabeln ska inte fylla synapsens gap eller korsa rubriker. Både bredd- och höjdändringar uppdaterar layout.
- **Animation:** spontana små laddningar/signaler genom synliga klarade banor, elektrisk nästa-cell-upplåsning och urladdning över bossens synaps. Motion Off ska stänga av dekorativ rörelse utan att förhindra progression/GO. Testa avbrott och scroll under/efter animation.
- **Prestanda:** immutable routeobjekt, progress-cache, återanvända shaderbuffertar och cache av Boxes-traybilder ersätter upprepade PlayerPrefs-/komponentuppslag och allokeringar under puls. Profilera innan nya prestandapåståenden; inga kvantifierade FPS-vinster är uppmätta. Granska cacheuppdatering, kontobyte och shaderkostnad, inte bara antal kodrader.
- **Native callback-livstid:** femte felet kan synkront stänga hela Fokus-barnet via bossen. MathKey, fel väggtryck och missad väggimpact returnerar nu före efterföljande text-/feedbackåtkomst. Bevara de regressionstesterna och leta efter motsvarande problem i övriga adaptrar.

## Var koden finns

- Karta: `frontend/Assets/Scripts/views/SagaPage.cs`, `SagaAxonGraphic.cs`, `SagaUnlockGraphic.cs`, `SagaBackdropGraphic.cs`.
- Shader/grafik: `frontend/Assets/Resources/Saga/MapProgress.shader` och samma resursmapp. `SagaMapGraphic.cs` är en äldre procedurvariant som inte instansieras av nuvarande målade karta; den har inte raderats som om den vore byggcache.
- Regler/progress/avslut: `frontend/Assets/Scripts/GamesScripts/General/SagaRules.cs`, `SagaFocusLevel.cs`, `SagaRoundContext.cs`, `SagaResultView.cs`, `SagaBossGame.cs`.
- Bräden: `SagaPairsBoard.cs`, `SagaBoxesBoard.cs`, `SagaBoxesLayout.cs`, `SagaBoxesDrop.cs`, `SagaSortBoard.cs`, `SagaSortSlot.cs`, `SagaFlashStudy.cs`, `SagaFlashCell.cs` i samma mapp.
- Delad integration: `ChainGame.cs`, `ChainOriginalPresentation.cs`, `SaysGame.cs`, `FocusGame.cs`; även `MenuNavigation.cs` och befintliga native prefabs/exportreferenser. Kontrollera att vanliga Training-/Focus-flöden bevaras.
- Bakgrund till senaste ändringen: `docs/SAGA-REVIEW-20261128.md`, synapsbildens provenance i `docs/SAGA-SYNAPSE-ASSET-20261127.md`.

## Verifiering som faktiskt körts

Separat Windowsprojekt: `C:\Users\IdrZog_MEM\SagaReview-20261123`, produktnamn `MemotopiaSagaValidation`. Unity: `C:\Users\IdrZog_MEM\UnityEditors\2022.3.62f2\Editor\Unity.exe`. Lägg inte tester mot riktiga användarkonton; editorvalideringen har syntetiska konton och produktnamnsspärr.

- `SagaAllValidation.Validate`: 240 regler/routestopp, minnesadaptrar, 80 fokuskonfigurationer, kontoisolering, reset-skydd och ordinarie native Fokus. Logg `validate-all-20261128.log`.
- Senare specifika regressioner: `SagaValidation.Validate` (`validate-initial-boss-clock-20261128.log`) och `SagaFocusValidation.ValidateWithNative` (`validate-focus-terminal-20261128.log`) täcker även initial bossklocka och terminala native felcallbacks.
- Verkligt play mode: `SagaPlayDriver.BeginMap`, `BeginBoss`, `BeginFocusBoss`. Loggar `play-manual-map-final-20261128.log`, `play-memory-boss-review-20261128.log`, `play-focus-boss-review-20261128.log`. MAP efter minst sex sekunders kvarliggande resultat, replay, scroll/upplåsning, motion-off, faktiska sex/fyra delspel, gemensam tid/hjärtan, paus/GO och separata bossresultat.
- `FlashingPairsBoardValidation.Validate`: gemensamt native bräde med synlig full-grid-studie, dolda recallkort, inmatningsspärrar, felhjärtan och 4/42 bilder på både telefon/surfplatta. Detta är **inte** ett färdigtestat Flashing Pairs-spel.
- Äldre C# 7.3/Unity-definieringar kompilerade med tillgängliga 2022-referenser. Därefter lyckades även riktig Unity2019 iOS-export och Xcode-kompilering av samma runtimekod.
- Skärmbilder av tolv kartsektioner, sidövergångar, telefon/surfplatta och spel/resultat finns utanför Git: `C:\Users\IdrZog_MEM\.codex\visualizations\2026\11\23\01a2076a-9e7d-73b3-95b4-7c92943c47de\saga-validation\review-20261128`.

Kör bara en Unity åt gången i samma projekt. Statiska valideringsmetoder körs med `-batchmode -quit -executeMethod ...`. Play-driver-metoder körs **utan `-quit`**, går själva in i play mode och avslutar när klara. Synka relevanta källor till testkopian först; kör inte fel/stale kopia. Tester med automatiskt korrekta svar bevisar integration, inte att sena bossar är rimligt svåra för människor. Telefonens grafik/känsla ska fortfarande granskas av Idriz.

## Öppet, avsiktligt och separata uppgifter

- **Boss-Flash är fortfarande 4x uppspelning** (`SagaRoundContext.FlashPlaybackSpeed`); Says 4.5x och SORT max fem sekunders studie i bossen. Idriz har upplevt Boss-Flash som för snabbt. Det finns ännu inget slutligt ersättningsbeslut för hastighet och totalbudget. Förbättra inte det tyst genom att samtidigt ändra bildantal/mål/tider. Balans behöver speltest och de föreskrivna källorna för nya förslag.
- **Flashing Pairs är bara ett Training-utkast, uttryckligen inte Saga.** `tools/flashing-pairs/` har template/installer utanför Unity Assets. Godkänt: 20 nivåer + Memory Athlete-vy, två par/tre sekunders studie på nivå 1, +1 par/+1 studie-sekund per nivå, alltid 60 sekunder recall; ingen statistik/XP/badge-registrering. Frågan om två olika associerade bilder eller två identiska är obesvarad. Kör inte installern och aktivera inte spelet innan svaret. Full controller, tid, progress, Athlete och Training-tile måste sedan verifieras.
- Appen är cirka **1,5 GB**. Tidigare undersökning pekar främst på stora resource-texturer och importer/komprimering; ingen texturkomprimeringsändring ingår. Många bildpresentatörer läser CPU-pixlar, så komprimera inte alla bilder blint. Profilera och testa en separat ändring.
- Unity 6-migrering/splash-test är en annan uppgift på en separat Windowskopia. Den är inte genomförd eller verifierad här. Uppgradera inte original, SDK:er eller plugins som del av denna review.

## Byggmiljö, skydd och aktuell telefon

- iOS byggs på `idrizzogaj@192.168.1.209`, endast hemnät. **Isolerad kopia:** `/Users/idrizzogaj/Projects/memotopia-saga-test-20261123/frontend`; original-Mac-repot har annat arbete och får inte pullas/resetas/skrivas över.
- Xcode-export, app och skript finns i syskonmappen `ios-build`. Aktuell signerad app: `DeviceBuild-2026112702/Build/Products/Release-iphoneos/memotopia.app`. Senaste fulla signerade backup: `Installed-2026112702.zip`, CRC/bundle/version verifierade. `Installed-2026112701.zip` finns också. Radera inte aktuellt bygge under installation och behåll verifierad senaste signerad backup.
- Androids separata staging-projekt: `C:\Users\IdrZog_MEM\MemotopiaAndroidBuild\Project`, Unity **2022.3.62f2**, inte ett Git-repo. Ingen Androidbuild av dessa ändringar har körts. Koden ska stödja båda Unity-versionerna; använd versionsvillkor för nya API:er.
- Bevara Apple native login, privacy-manifest, signering och befintliga framsteg. Läs/lagra aldrig granskningskontots lösenord, nycklar, keystore, .p8 eller env-filer. Idriz anger signeringslösenord lokalt. Loggar, apppaket, userdata och caches ska inte till Git. Rör inte `C:\Users\IdrZog_MEM\.android-signing`.
- Inga serverändringar utan Idriz godkännande via Macen, inga butiksbyggen/uppladdningar. Captain Zogaj och Memo Gym är andra projekt. Avvisa cookie-bannrar. Använd bara abonnemangets kvot och stanna vid 90 procent.
- Rensning: tidigare genererade Saga-byggen/cacher får rensas enligt `AGENTS.md` med sökvägs-/processkontroll och verifierad senaste appbackup. Den gamla specifika Unity6-installationsfilen på 4,7 GiB raderades med uttryckligt ja. Automatisk granskning avvisade radering av **originalprojektets** importcache; den har inte rörts. Använd inte det avvisade skriptet eller bredda rensningen på eget initiativ.
- Enda telefonmålet: ägarens iPhone16, CoreDevice-ID `2CB1A144-09A8-5249-908B-1CDDB7054B5B`, bundle `com.retention.memotopia`. Inga andra telefoner får väljas.
- Två installationer misslyckades med `CoreDeviceError 4000 / RemotePairingError 1001` innan tunnel öppnades. En begränsad omstart av samma användares CoreDeviceService hjälpte inte direkt. Ingen omparning/dataradering gjordes. **Passiv `tunnelState=disconnected` räcker inte för slutsatsen att telefonen är på fel nät**; ett nytt aktivt `device info details`-anrop lyckades när Idriz sade att telefonen var där, och rapporterade connected/localNetwork.
- Install-only-försöket `install-saga-2026112702-recheck2.sh` använde separata `install-2026112702-recheck2.log/json` och nådde 900-sekundersgränsen efter tunnel/DDI/usage assertion. Ett sista försök efter ny begränsad omstart av den egna CoreDevice-tjänsten, `install-saga-2026112702-recheck3.sh`, nådde 180-sekundersgränsen på samma ställe. Ingen ny Unity-/Xcode-kompilering eller signering behövs för en retry. Efter installation: verifiera bara detta bundle-id med `xcrun devicectl device info apps --device <owner-id> --bundle-id com.retention.memotopia --json-output <outside-git>`. Installationsskriptet startar appen med terminate-existing; en låst telefon kan kräva manuell öppning även om installationen lyckades.

## Slutligt installationsutfall vid överlämning

**Signerad 2702 är bevarad; installationen är inte verifierad.** Recheck2 fick timeout900s och recheck3 timeout180s, trots öppnad tunnel/DDI/usage assertion. Senaste lyckade direkta apps-query visade **2.2.0 / 2026112701**. Den avslutande queryn fick själv timeout30s, så påstå inte att2702 finns på telefonen. Launch kördes inte. Inget devicectl-installationsprogram lämnades aktivt.

Den färdiga signerade2702appen och dess CRC-verifierade ZIP-backup finns kvar. Installationsproblemet är separat från kodreviewn och kräver inte ett nytt bygge eller nytt versionsnummer. Samordna nästa fysiska/transportbaserade felsökningssteg med Idriz; fortsätt inte i en obegränsad loop av identiska Wi-Fi-försök. Inga omparningar, app-/användardataraderingar eller ingrepp i andra telefoner är godkända.
