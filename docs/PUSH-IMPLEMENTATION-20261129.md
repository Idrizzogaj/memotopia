# Challenge push implementation — 2026-11-29

## Actual status

Implemented on `codex/saga`, with providers disabled unless `PUSH_ENABLED=true`.
This is **not yet deployed, installed on a phone, or verified end to end**.
The existing production backend and its player data are unchanged by this push work.
The earlier Training/Flashing Pairs/SORT server deployment remains active.

Provider setup approved by Idriz:

- Apple: Push Notifications enabled only for `com.retention.memotopia`.
  Two topic-specific keys, one sandbox and one production, were created.
  Their `.p8` files exist locally outside Git. Do not copy their contents into logs or documentation.
- Firebase: project `memotopia-b2742`, Android package `com.zogajretention.memotopia`.
  Spark plan, no billing enabled; optional Analytics and Gemini were disabled during creation.
  FCM HTTP v1 is enabled. Legacy messaging is not used.
- Service account `memotopia-push@memotopia-b2742.iam.gserviceaccount.com` has the custom
  `memotopiaPushSender` role with **only** `cloudmessaging.messages.create` in this project.
  One JSON key was created. Google's UI reported a download, but neither that file nor
  `google-services.json` has been located on the Windows filesystem. Idriz has been asked for
  their file paths. Do not create replacement keys or revoke the existing key without checking with him.

## Implementation

The app offers notification permission after a sent challenge, with a Notifications control
in the online player view. No first-launch permission dialog is added. Notifications contain
generic English text, no player names, game scores, or login information. Tapping opens the
current account's challenge inbox when gameplay is no longer active; it never accepts a match.

iOS uses native APNs and `UNUserNotificationCenter`, preserving Unity's existing app controller
and Apple Sign-In. Xcode export adds UserNotifications and the Push Notifications capability,
merging existing entitlements. Development signing uses sandbox. **TestFlight uses production**.
The final signed app's entitlement must be checked before a device test.

Android uses a small native library and Firebase Messaging 25.1.3, maintaining minSdk 23.
It requests Android 13 notification permission and displays data-only FCM messages after
checking the current local opt-in and account-binding revision. Analytics is not added.
The app still needs its local Firebase resources before Android can be built.

The server uses Node 12 built-in HTTPS/HTTP2/crypto; no Node, Unity, database or SDK upgrade
is required for the backend/iOS integration. Challenge events are queued in the same
transaction as Sprint changes. Worker claims use PostgreSQL `SKIP LOCKED`, bounded retries,
event/device uniqueness, expiry, and rechecks for blocks, match state, and current account.
Foreground leases defer delivery rather than dropping a notification when an app is killed.

Installation registrations use an authenticated, token-free preparation step, a random local
proof, and increasing revisions. The proof-only logout endpoint can only revoke an existing
installation; it cannot create one or associate an account. Late requests cannot restore
a logged-out binding. Account deletion cascades active registrations and jobs. Anonymous,
token-free revocation markers can remain until the 90-day cleanup to reject delayed requests.
Device tokens are required server-side for delivery, never included in application logs or Git.

## Verification performed

- 20 push unit tests plus 5 existing challenge-result tests passed. ES256 and RS256 signatures
  were cryptographically verified; registration guards and safe database error handling were tested.
- Candidate backend compiled against the existing production Node 12 image without dependency changes.
  Disposable PostgreSQL integration tests passed: actual Sprint invitation/response hooks,
  concurrent workers, deduplication, logout/first-registration races, account changes, blocking,
  foreground deferral, invalid tokens, refreshed tokens, transactional rollback and account deletion.
  No production database or provider network was used. Candidate audit:
  `/opt/memotopia/backups/push-test-20261129-088f9297e8ee/integration.log`.
- Managed runtime code compiled using Unity 2022 references with the older Unity preprocessor
  definitions. The separate non-Editor iOS and Android C# branches also compiled, as did the
  Android editor build guard. These are compatibility checks, not a full Unity 2019 app build.
- Native iOS source passed Clang syntax checking on the Mac using the actual Unity 2019 export
  headers and installed iPhone SDK. Linking, signing and phone delivery remain untested.
- Android library compiled and packed with Gradle 8.13/AGP 8.13, and with Unity 2022's
  Gradle 7.5.1/AGP 7.4.2. The latter required the already-installed SDK 36.1 AAPT2 executable
  to read compileSdk 36 resources. This override was used only in the isolated test project.
  The Android staging export must receive the same compatible AAPT2 setting before a full build.
  No APK/AAB or device delivery has been tested.
- Public Firebase configuration conversion tests use synthetic data and reject server credentials,
  wrong projects, missing/ambiguous packages and incomplete options.

Validation artifacts are outside the repository under the isolated `saga-validation` workspace.

## Remaining rollout steps

1. Locate the two Google files. Keep the service-account JSON and APNs private keys outside all
   repositories and app projects. Copy server credentials only through the Mac, with owner approval,
   restrictive file permissions and read-only mounts. Never print their contents.
2. Generate the public Android resources locally, for example:

   ```powershell
   python tools/configure-push-android.py --config "<local google-services.json path>" --project "C:\Users\IdrZog_MEM\MemotopiaAndroidBuild\Project"
   ```

   This copies only the new Android push library and writes its ignored `res/values/push-provider.xml`.
   The Unity pre-build guard rejects a missing resource file. The JSON and generated XML must not be committed.
3. Prepare a reviewable backend rollout: database backup, the additive
   `1795900001000-AddChallengePush` migration, credential mounts and provider variables. Keep
   `PUSH_ENABLED` unset/false until approved activation. The migration's down method deliberately
   preserves notification data. A rollback should disable the worker and restore the prior backend image.
4. The live Sprint source is older than Saga's existing rematch/rate-limit fix. The tested candidate
   includes that existing fix as well as push hooks. Account for it when reviewing the deployment diff.
5. Ask before a new phone build. Keep marketing version `2.2.0`; the next minimal test counter is
   `2026112704` after the prepared `2703`. Refresh provisioning for the new Apple capability and verify
   actual signed entitlements. Test both permission choices, app foreground/background/terminated,
   notification taps, logout/account changes, blocking and invitations/results on controlled accounts.
6. Review privacy policy and store disclosure forms for notification identifiers before any store submission.
   No store upload is authorized here.

Provider environment variables (names only, no values in Git):
`PUSH_ENABLED`, `APNS_TEAM_ID`, `APNS_SANDBOX_KEY_PATH`, `APNS_SANDBOX_KEY_ID`,
`APNS_PRODUCTION_KEY_PATH`, `APNS_PRODUCTION_KEY_ID`, `FCM_CREDENTIALS_PATH`.

## Primary technical references

- [Apple APNs registration](https://developer.apple.com/documentation/usernotifications/registering-your-app-with-apns)
- [Apple token authentication](https://developer.apple.com/documentation/usernotifications/establishing-a-token-based-connection-to-apns)
- [Apple signing environments, including TestFlight](https://developer.apple.com/documentation/bundleresources/entitlements/aps-environment)
- [FCM HTTP v1](https://firebase.google.com/docs/cloud-messaging/send/v1-api)
- [FCM Android setup](https://firebase.google.com/docs/cloud-messaging/android/get-started)
- [Firebase Android release notes](https://firebase.google.com/support/release-notes/android)
- [Google's JSON-to-resource mapping and custom-build resource support](https://firebase.google.com/docs/android/google-services-plugin-and-file)
- [FCM IAM permissions](https://docs.cloud.google.com/iam/docs/roles-permissions/firebasecloudmessaging)
- [Android notification permission](https://developer.android.com/develop/ui/views/notifications/notification-permission)
