using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Renders the refreshed Training hub, the challenge game picker and the four Focus games to PNG files, so the look can be
// reviewed without a phone:  Unity -batchmode -executeMethod UiRefreshPreview.Run   (needs graphics, so no -nographics).
public static class UiRefreshPreview {
 const string Out = "../UiRefreshReview/";
 static GameObject root; static Camera cam; static RectTransform rect;

 static void Stage(int w, int h) {
  if (root != null) Object.DestroyImmediate(root);
  if (cam != null) Object.DestroyImmediate(cam.gameObject);
  root = new GameObject("UI refresh preview", typeof(RectTransform), typeof(Canvas));
  rect = (RectTransform)root.transform; rect.sizeDelta = new Vector2(w, h);
  var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace;
  cam = new GameObject("Preview camera", typeof(Camera)).GetComponent<Camera>();
  cam.orthographic = true; cam.orthographicSize = h / 2f; cam.transform.position = new Vector3(0, 0, -20); cam.nearClipPlane = .1f; cam.farClipPlane = 1000;
  cam.cullingMask = 1 << 30; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.white; canvas.worldCamera = cam;
 }

 static void Capture(string name, int w, int h) {
  foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 30;
  foreach (var g in root.GetComponentsInChildren<Graphic>(true)) g.SetAllDirty();
  Canvas.ForceUpdateCanvases();
  var target = new RenderTexture(w, h, 24); cam.targetTexture = target; cam.Render();
  var prior = RenderTexture.active; RenderTexture.active = target;
  var tex = new Texture2D(w, h, TextureFormat.RGBA32, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
  Directory.CreateDirectory(Out); File.WriteAllBytes(Out + name + ".png", tex.EncodeToPNG());
  cam.targetTexture = null; RenderTexture.active = prior; Object.DestroyImmediate(tex); Object.DestroyImmediate(target);
  Debug.Log("UI_REFRESH_SAVED " + name);
 }

 public static void Run() {
  Assets.Script.Constants.UserConstants.s_user = new Assets.Script.Models.User { id = 1999999966 };
  // 1) The Training hub (Memory + Focus) and the challenge game picker, on the real menu scene.
  EditorSceneManager.OpenScene("Assets/_Scenes/GameMenu.unity");
  var menu = Object.FindObjectOfType<MenuNavigation>();
  var challenge = Resources.FindObjectsOfTypeAll<ChallengeNavigation>().FirstOrDefault(n => n.gameObject.scene.IsValid());
  Stage(945, 2048);
  var training = (RectTransform)menu.trainingScreen.transform;
  training.SetParent(rect, false); training.anchorMin = Vector2.zero; training.anchorMax = Vector2.one; training.offsetMin = training.offsetMax = Vector2.zero; training.gameObject.SetActive(true);
  var host = new GameObject("ContentSelectorBar", typeof(RectTransform)); host.transform.SetParent(training, false);
  var bar = host.AddComponent<ContentSelectorBar>();
  var build = (System.Collections.IEnumerator)typeof(ContentSelectorBar).GetMethod("Build", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(bar, new object[] { training });
  while (build.MoveNext()) { }
  Capture("hub-phone", 945, 2048);
  training.gameObject.SetActive(false);
  if (challenge != null) {
   TrainingHubLayout.ApplyChallenge(challenge);
   var screen = (RectTransform)challenge.challengeGameScreen.transform;
   screen.SetParent(rect, false); screen.anchorMin = Vector2.zero; screen.anchorMax = Vector2.one; screen.offsetMin = screen.offsetMax = Vector2.zero; screen.gameObject.SetActive(true);
   Capture("challenge-phone", 945, 2048);
  }
  // 2) The four Focus games, before START and right after it.
  EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
  string[] names = { "math", "boxes", "flash", "chain" };
  var flags = BindingFlags.NonPublic | BindingFlags.Instance;
  for (int kind = 0; kind < 4; kind++) {
   Stage(800, 1734);
   var game = FocusGame.Open(rect, kind);
   Capture("focus-" + names[kind] + "-ready", 800, 1734);
   game.Begin();
   Capture("focus-" + names[kind] + "-play", 800, 1734);
   typeof(FocusGame).GetMethod("Close", BindingFlags.Public | BindingFlags.Instance).Invoke(game, null);
  }
  Debug.Log("UI_REFRESH_PREVIEW_DONE");
 }

 // Renders the Settings screen in three states: locked (new player), unlocked with a mix, and The Deck - each at the top and scrolled down.
 public static void RunSettings() {
  Assets.Script.Constants.UserConstants.s_user = new Assets.Script.Models.User { id = 1999999966 };
  EditorSceneManager.OpenScene("Assets/_Scenes/GameMenu.unity");
  var menu = Object.FindObjectOfType<MenuNavigation>();
  Stage(945, 2048);
  MemorySettingsPanel.Ensure(menu);
  var panel = menu.GetComponent<MemorySettingsPanel>();
  panel.Open();
  var overlay = GameObject.Find("MemorySettings");
  overlay.transform.SetParent(rect, false);
  var scroll = overlay.GetComponentInChildren<ScrollRect>();
  System.Action<string> shoot = name => {
   Canvas.ForceUpdateCanvases(); scroll.content.anchoredPosition = Vector2.zero; Capture(name + "-top", 945, 2048);
   Canvas.ForceUpdateCanvases(); scroll.content.anchoredPosition = new Vector2(0, Mathf.Max(0, scroll.content.rect.height - scroll.viewport.rect.height)); Capture(name + "-bottom", 945, 2048);
   scroll.content.anchoredPosition = Vector2.zero;
  };
  shoot("settings-new");
  foreach (var key in new[] { "memory-athlete", "tip-major-system" }) { GameManager.UnlockAchievement(key); GameManager.ConfirmAchievement(key); }
  CardFaces.Selected = CardFaces.Choice.Images | CardFaces.Choice.Words; MemorySettings.Practice = true;
  panel.Open(); shoot("settings-athlete");
  CardFaces.Selected = CardFaces.Choice.Deck; MemorySettings.DeckMode = DeckDisplay.Cards;
  panel.Open(); shoot("settings-deck");
  Debug.Log("UI_REFRESH_PREVIEW_DONE");
 }

 // Lists the objects of the Home and Account screens (name, image, text, size) so they can be restyled from code.
 public static void DumpHome() {
  EditorSceneManager.OpenScene("Assets/_Scenes/GameMenu.unity");
  var sb = new System.Text.StringBuilder();
  var nav = Object.FindObjectOfType<MenuNavigation>();
  foreach (var root in new[] { nav.accountScreen.transform, Resources.FindObjectsOfTypeAll<RectTransform>().First(r => r.gameObject.scene.IsValid() && r.name == "Home") })
   foreach (var t in root.GetComponentsInChildren<RectTransform>(true)) {
    int depth = 0; for (Transform p = t; p != root; p = p.parent) depth++;
    var img = t.GetComponent<Image>(); var txt = t.GetComponent<Text>();
    sb.AppendLine(new string(' ', depth * 2) + t.name + " [" + (int)t.rect.width + "x" + (int)t.rect.height + "]" + (img != null ? " img=" + (img.sprite != null ? img.sprite.name : "none") + "/" + img.type : "") + (txt != null ? " text='" + txt.text.Replace("\n", "|") + "' " + txt.font.name + " " + txt.fontSize : "") + (t.GetComponent<Button>() != null ? " BUTTON" : ""));
   }
  File.WriteAllText(Out + "home-dump.txt", sb.ToString());
  Debug.Log("UI_REFRESH_PREVIEW_DONE");
 }

 // Renders every step of the first-run tour over Home.
 public static void RunTour() {
  Assets.Script.Constants.UserConstants.s_user = new Assets.Script.Models.User { id = 1999999966 };
  EditorSceneManager.OpenScene("Assets/_Scenes/GameMenu.unity");
  var canvas = Resources.FindObjectsOfTypeAll<Canvas>().First(c => c.gameObject.scene.IsValid() && c.name == "Canvas");
  var area = canvas.gameObject.AddComponent<MobileSafeArea>(); area.Apply(new Rect(0, 102, 1179, 2277), 1179, 2556);
  foreach (var tutorial in canvas.GetComponentsInChildren<TutorialController>(true)) tutorial.DisableTutorialObjects(true);
  var menu = Object.FindObjectOfType<MenuNavigation>();
  HomeStyle.Apply(menu);
  var home = area.Content.Find("Home");
  foreach (Transform child in area.Content) child.gameObject.SetActive(child == home);
  FlowValidation.Save(canvas, "tour-0");
  for (int step = 0; step < 8; step++) {
   var tour = Onboarding.Run(menu, "home", step);
   FlowValidation.Save(canvas, "tour-" + (step + 1));
   Object.DestroyImmediate(tour);
  }
  Debug.Log("UI_REFRESH_PREVIEW_DONE");
 }

 // Lists the objects of Training, Challenge and Statistics (depth <= 3) so the tour can point at them.
 public static void DumpScreens() {
  Assets.Script.Constants.UserConstants.s_user = new Assets.Script.Models.User { id = 1999999966 };
  EditorSceneManager.OpenScene("Assets/_Scenes/GameMenu.unity");
  var menu = Object.FindObjectOfType<MenuNavigation>();
  var challenge = Resources.FindObjectsOfTypeAll<ChallengeNavigation>().FirstOrDefault(n => n.gameObject.scene.IsValid());
  Stage(945, 2048);
  var training = (RectTransform)menu.trainingScreen.transform;
  training.SetParent(rect, false); training.anchorMin = Vector2.zero; training.anchorMax = Vector2.one; training.offsetMin = training.offsetMax = Vector2.zero; training.gameObject.SetActive(true);
  var host = new GameObject("ContentSelectorBar", typeof(RectTransform)); host.transform.SetParent(training, false);
  var bar = host.AddComponent<ContentSelectorBar>();
  var build = (System.Collections.IEnumerator)typeof(ContentSelectorBar).GetMethod("Build", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(bar, new object[] { training });
  while (build.MoveNext()) { }
  if (challenge != null) TrainingHubLayout.ApplyChallenge(challenge);
  var sb = new System.Text.StringBuilder();
  foreach (var root in new Transform[] { menu.tipsScreen.transform, menu.videoScreen.transform }) {
   if (root == null) continue;
   sb.AppendLine("=== " + root.name);
   foreach (var t in root.GetComponentsInChildren<RectTransform>(false)) {
    int depth = 0; for (Transform p = t; p != root; p = p.parent) depth++;
    if (depth > 3) continue;
    var txt = t.GetComponent<Text>();
    sb.AppendLine(new string(' ', depth * 2) + t.name + " [" + (int)t.rect.width + "x" + (int)t.rect.height + "]" + (txt != null ? " text='" + txt.text.Replace("\n", "|") + "'" : "") + (t.GetComponent<Button>() != null ? " BUTTON" : ""));
   }
  }
  File.WriteAllText(Out + "screens-dump2.txt", sb.ToString());
  Debug.Log("UI_REFRESH_PREVIEW_DONE");
 }

 // Renders the tours of Training, Challenge and Statistics, every step.
 public static void RunScreenTours() {
  Assets.Script.Constants.UserConstants.s_user = new Assets.Script.Models.User { id = 1999999966 };
  EditorSceneManager.OpenScene("Assets/_Scenes/GameMenu.unity");
  var menu = Object.FindObjectOfType<MenuNavigation>();
  var challenge = Resources.FindObjectsOfTypeAll<ChallengeNavigation>().FirstOrDefault(n => n.gameObject.scene.IsValid());
  Stage(945, 2048);
  var training = (RectTransform)menu.trainingScreen.transform;
  training.SetParent(rect, false); training.anchorMin = Vector2.zero; training.anchorMax = Vector2.one; training.offsetMin = training.offsetMax = Vector2.zero; training.gameObject.SetActive(true);
  var host = new GameObject("ContentSelectorBar", typeof(RectTransform)); host.transform.SetParent(training, false);
  var bar = host.AddComponent<ContentSelectorBar>();
  var build = (System.Collections.IEnumerator)typeof(ContentSelectorBar).GetMethod("Build", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(bar, new object[] { training });
  while (build.MoveNext()) { }
  for (int step = 0; step < 5; step++) { var tour = Onboarding.Run(menu, "training", step); Capture("tour-training-" + (step + 1), 945, 2048); Object.DestroyImmediate(tour); }
  training.gameObject.SetActive(false);
  TrainingHubLayout.ApplyChallenge(challenge);
  var screen = (RectTransform)challenge.challengeGameScreen.transform;
  screen.SetParent(rect, false); screen.anchorMin = Vector2.zero; screen.anchorMax = Vector2.one; screen.offsetMin = screen.offsetMax = Vector2.zero; screen.gameObject.SetActive(true);
  for (int step = 0; step < 5; step++) { var tour = Onboarding.Run(menu, "challenge", step); Capture("tour-challenge-" + (step + 1), 945, 2048); Object.DestroyImmediate(tour); }
  screen.gameObject.SetActive(false);
  var stats = (RectTransform)menu.statisticsScreen.transform;
  stats.SetParent(rect, false); stats.anchorMin = Vector2.zero; stats.anchorMax = Vector2.one; stats.offsetMin = stats.offsetMax = Vector2.zero; stats.gameObject.SetActive(true);
  for (int step = 0; step < 5; step++) { var tour = Onboarding.Run(menu, "statistics", step); Capture("tour-statistics-" + (step + 1), 945, 2048); Object.DestroyImmediate(tour); }
  Debug.Log("UI_REFRESH_PREVIEW_DONE");
 }

 // Renders the tours of Tips, Videos and Settings.
 public static void RunMoreTours() {
  Assets.Script.Constants.UserConstants.s_user = new Assets.Script.Models.User { id = 1999999966 };
  EditorSceneManager.OpenScene("Assets/_Scenes/GameMenu.unity");
  var menu = Object.FindObjectOfType<MenuNavigation>();
  Stage(945, 2048);
  TipsEnhancer.Ensure(menu); VideosEnhancer.Ensure(menu);
  Show(menu.tipsScreen, "tips", 4);
  Show(menu.videoScreen, "videos", 3);
  MemorySettingsPanel.Ensure(menu);
  menu.GetComponent<MemorySettingsPanel>().Open();
  var overlay = GameObject.Find("MemorySettings"); overlay.transform.SetParent(rect, false);
  for (int step = 0; step < 5; step++) { var tour = Onboarding.Run(menu, "settings", step); Capture("tour-settings-" + (step + 1), 945, 2048); Object.DestroyImmediate(tour); }
  Debug.Log("UI_REFRESH_PREVIEW_DONE");
 }
 static void Show(GameObject screen, string name, int steps) {
  var menu = Object.FindObjectOfType<MenuNavigation>();
  var t = (RectTransform)screen.transform;
  t.SetParent(rect, false); t.anchorMin = Vector2.zero; t.anchorMax = Vector2.one; t.offsetMin = t.offsetMax = Vector2.zero; screen.SetActive(true);
  Canvas.ForceUpdateCanvases();
  for (int step = 0; step < steps; step++) { var tour = Onboarding.Run(menu, name, step); Capture("tour-" + name + "-" + (step + 1), 945, 2048); Object.DestroyImmediate(tour); }
  screen.SetActive(false);
 }

 // Renders Home with the streak card, and the "Your day" sheet, for a new player and for one on a 6-day streak.
 public static void RunStreak() {
  Assets.Script.Constants.UserConstants.s_user = new Assets.Script.Models.User { id = 1999999966 };
  EditorSceneManager.OpenScene("Assets/_Scenes/GameMenu.unity");
  var canvas = Resources.FindObjectsOfTypeAll<Canvas>().First(c => c.gameObject.scene.IsValid() && c.name == "Canvas");
  var area = canvas.gameObject.AddComponent<MobileSafeArea>(); area.Apply(new Rect(0, 102, 1179, 2277), 1179, 2556);
  foreach (var tutorial in canvas.GetComponentsInChildren<TutorialController>(true)) tutorial.DisableTutorialObjects(true);
  var menu = Object.FindObjectOfType<MenuNavigation>();
  HomeStyle.Apply(menu);
  var home = area.Content.Find("Home");
  foreach (Transform child in area.Content) child.gameObject.SetActive(child == home);
  FlowValidation.Save(canvas, "streak-0");
  DailyStreak.AttachHome(menu);
  FlowValidation.Save(canvas, "streak-home-new");
  var overlay = DailyStreakSheet(menu); FlowValidation.Save(canvas, "streak-sheet-new"); Object.DestroyImmediate(overlay);
  string prefix = "streak.v1.1999999966.";
  int today = DailyStreak.Today();
  PlayerPrefs.SetInt(prefix + "last", today); PlayerPrefs.SetInt(prefix + "count", 6); PlayerPrefs.SetInt(prefix + "best", 9); PlayerPrefs.SetInt(prefix + "mask", 0x7F & ~(1 << 3)); PlayerPrefs.SetInt(prefix + "rounds", 2); PlayerPrefs.SetInt(prefix + "rest", 1);
  var card = home.Find("Streak card"); foreach (var mb in card.GetComponents<MonoBehaviour>()) if (mb.GetType().Name == "StreakCard") mb.GetType().GetMethod("Build").Invoke(mb, null);
  FlowValidation.Save(canvas, "streak-home-six");
  overlay = DailyStreakSheet(menu); FlowValidation.Save(canvas, "streak-sheet-six"); Object.DestroyImmediate(overlay);
  PlayerPrefs.DeleteKey(prefix + "last"); PlayerPrefs.DeleteKey(prefix + "count"); PlayerPrefs.DeleteKey(prefix + "best"); PlayerPrefs.DeleteKey(prefix + "mask"); PlayerPrefs.DeleteKey(prefix + "rounds"); PlayerPrefs.DeleteKey(prefix + "rest");
  Debug.Log("UI_REFRESH_PREVIEW_DONE");
 }
 static GameObject DailyStreakSheet(MenuNavigation menu) {
  DailyStreak.OpenSheet(menu);
  var root = menu.homeScreen.GetComponentInParent<Canvas>().rootCanvas.transform;
  return root.GetChild(root.childCount - 1).gameObject;
 }

 // Renders the login screen with "Try a game first", the guest game, and the result card.
 public static void RunGuest() {
  EditorSceneManager.OpenScene("Assets/_Scenes/LoginScene.unity");
  var canvas = Resources.FindObjectsOfTypeAll<Canvas>().First(c => c.gameObject.scene.IsValid() && c.isRootCanvas);
  var area = canvas.gameObject.GetComponent<MobileSafeArea>();
  FlowValidation.Save(canvas, "guest-0");
  GuestDemo.Attach(canvas);
  FlowValidation.Save(canvas, "guest-login");
  typeof(GuestDemo).GetMethod("Start", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);
  FlowValidation.Save(canvas, "guest-ready");
  var game = Object.FindObjectsOfType<FocusGame>().First();
  game.Begin();
  FlowValidation.Save(canvas, "guest-play");
  GuestDemo.Result(14, 9, 1);
  FlowValidation.Save(canvas, "guest-result");
  Debug.Log("UI_REFRESH_PREVIEW_DONE");
 }

 public static void DumpLogin() {
  EditorSceneManager.OpenScene("Assets/_Scenes/LoginScene.unity");
  var all = Resources.FindObjectsOfTypeAll<Canvas>().Where(c => c.gameObject.scene.IsValid() && c.isRootCanvas).ToArray();
  var sb = new System.Text.StringBuilder(); foreach (var c0 in all) sb.AppendLine("CANVAS " + c0.name + " auth=" + (c0.GetComponentInChildren<AuthView>(true) != null));
  var canvas = all.First(c => c.name == "Canvas");
  foreach (var t in canvas.GetComponentsInChildren<RectTransform>(true)) {
   int depth = 0; for (Transform p = t; p != canvas.transform; p = p.parent) depth++;
   if (depth > 4) continue;
   var txt = t.GetComponent<Text>(); var tmp = t.GetComponent<TMPro.TMP_Text>();
   sb.AppendLine(new string(' ', depth * 2) + t.name + (t.gameObject.activeSelf ? "" : " (inactive)") + " anchors " + t.anchorMin + "-" + t.anchorMax + " pos " + t.anchoredPosition + " size " + t.sizeDelta + (txt != null ? " text='" + txt.text + "'" : "") + (tmp != null ? " tmp='" + tmp.text + "'" : "") + (t.GetComponent<Button>() != null ? " BUTTON" : ""));
  }
  File.WriteAllText(Out + "login-dump.txt", sb.ToString());
  Debug.Log("UI_REFRESH_PREVIEW_DONE");
 }

 // Renders the global score list with gold, silver and bronze and the crown.
 public static void RunTop100() {
  Assets.Script.Constants.UserConstants.s_user = new Assets.Script.Models.User { id = 5 };
  EditorSceneManager.OpenScene("Assets/_Scenes/GameMenu.unity");
  var canvas = Resources.FindObjectsOfTypeAll<Canvas>().First(c => c.gameObject.scene.IsValid() && c.name == "Canvas");
  var area = canvas.gameObject.AddComponent<MobileSafeArea>(); area.Apply(new Rect(0, 102, 1179, 2277), 1179, 2556);
  foreach (var tutorial in canvas.GetComponentsInChildren<TutorialController>(true)) tutorial.DisableTutorialObjects(true);
  var overlay = ChainGame.Panel(canvas.transform, "Global top 100", Vector2.zero, Vector2.one, Color.white);
  var title = ChainGame.Label(overlay.transform, "Global score", new Vector2(.2f, .915f), new Vector2(.8f, .975f), 46, ChainGame.Ink); title.fontStyle = FontStyle.Bold;
  var list = new GameObject("List", typeof(RectTransform), typeof(VerticalLayoutGroup)); list.transform.SetParent(overlay.transform, false);
  var lr = (RectTransform)list.transform; lr.anchorMin = new Vector2(.04f, .4f); lr.anchorMax = new Vector2(.96f, .88f); lr.offsetMin = lr.offsetMax = Vector2.zero;
  var vg = list.GetComponent<VerticalLayoutGroup>(); vg.spacing = 10; vg.childControlHeight = true; vg.childForceExpandHeight = false; vg.childControlWidth = true; vg.childForceExpandWidth = true; vg.childAlignment = TextAnchor.UpperCenter;
  var row = typeof(GlobalTop100).GetMethod("Row", BindingFlags.NonPublic | BindingFlags.Static);
  string[] names = { "Edmond Laja", "Chief Brain", "Drita Berisha", "Flamur Krasniqi", "Memo Fan" };
  int[] xps = { 4210, 3980, 3544, 2100, 1650 };
  for (int i = 0; i < names.Length; i++) {
   var s = new UserStatistics { xp = xps[i], user = new Assets.Script.Models.User { id = i + 1, username = names[i] } };
   row.Invoke(null, new object[] { list.transform, s, i + 1, 5 });
  }
  Canvas.ForceUpdateCanvases();
  FlowValidation.Save(canvas, "top100");
  Debug.Log("UI_REFRESH_PREVIEW_DONE");
 }

 // Renders the live room with made-up answers from the server (messages, a game proposal from the friend).
 // Every state of the live room, one picture each: a question to answer, picking a game, before a live challenge, the friend has left, waiting for the result.
 public static void RunRoomStates() {
  Assets.Script.Constants.UserConstants.s_user = new Assets.Script.Models.User { id = 5 };
  EditorSceneManager.OpenScene("Assets/_Scenes/GameMenu.unity");
  var canvas = Resources.FindObjectsOfTypeAll<Canvas>().First(c => c.gameObject.scene.IsValid() && c.name == "Canvas");
  var area = canvas.gameObject.AddComponent<MobileSafeArea>(); area.Apply(new Rect(0, 102, 1179, 2277), 1179, 2556);
  foreach (var tutorial in canvas.GetComponentsInChildren<TutorialController>(true)) tutorial.DisableTutorialObjects(true);
  string proposal = "null", left = "0";
  SprintAPI.EditorTransport = (path, body, ok, fail) => ok("{\"serverTime\":1,\"me\":5,\"otherId\":7,\"leftBy\":" + left + ",\"otherPresent\":true,\"messages\":[" +
   "{\"id\":1,\"from\":7,\"kind\":\"phrase\",\"code\":0,\"at\":1},{\"id\":2,\"from\":5,\"kind\":\"phrase\",\"code\":2,\"at\":2},{\"id\":3,\"from\":7,\"kind\":\"emoji\",\"code\":0,\"at\":3},{\"id\":4,\"from\":5,\"kind\":\"emoji\",\"code\":8,\"at\":4},{\"id\":5,\"from\":7,\"kind\":\"phrase\",\"code\":9,\"at\":5}]," +
   "\"proposal\":" + proposal + "}");
  proposal = "{\"from\":7,\"game\":\"Flash\",\"state\":\"pending\"}";
  LiveRoom.Open(null, canvas.transform, 7, "QeQe1"); Canvas.ForceUpdateCanvases(); FlowValidation.Save(canvas, "room-question");
  proposal = "null";
  LiveRoom.Open(null, canvas.transform, 7, "QeQe1"); Canvas.ForceUpdateCanvases(); FlowValidation.Save(canvas, "room-pick");
  LiveRoom.Open(null, canvas.transform, 7, "QeQe1", () => { }, "Pairs"); Canvas.ForceUpdateCanvases(); FlowValidation.Save(canvas, "room-live-start");
  left = "7";
  LiveRoom.Open(null, canvas.transform, 7, "QeQe1"); Canvas.ForceUpdateCanvases(); FlowValidation.Save(canvas, "room-left");
  left = "0";
  SprintLobby.Latest = new SprintBattleView { id = 1, done = false };
  LiveRoom.Open(null, canvas.transform, 7, "QeQe1"); LiveRoom.Resume(null, canvas.transform); Canvas.ForceUpdateCanvases(); FlowValidation.Save(canvas, "room-waiting");
  Debug.Log("UI_REFRESH_PREVIEW_DONE");
 }
 // A friend's profile with the new Room and Unfriend buttons.
 public static void RunProfile() {
  Assets.Script.Constants.UserConstants.s_user = new Assets.Script.Models.User { id = 5 };
  EditorSceneManager.OpenScene("Assets/_Scenes/GameMenu.unity");
  var canvas = Resources.FindObjectsOfTypeAll<Canvas>().First(c => c.gameObject.scene.IsValid() && c.name == "Canvas");
  var area = canvas.gameObject.AddComponent<MobileSafeArea>(); area.Apply(new Rect(0, 102, 1179, 2277), 1179, 2556);
  foreach (var tutorial in canvas.GetComponentsInChildren<TutorialController>(true)) tutorial.DisableTutorialObjects(true);
  var nav = Resources.FindObjectsOfTypeAll<ChallengeNavigation>().First(n => n.gameObject.scene.IsValid());
  var live = LiveChallenges.Attach(nav);
  var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
  var friend = new SocialPlayer { id = 7, username = "QeQe1", accepted = true, requesterId = 5 };
  typeof(LiveChallenges).GetField("settings", flags).SetValue(live, new SocialSettings { friends = new[] { friend } });
  typeof(LiveChallenges).GetField("online", flags).SetValue(live, new OnlinePlayers { players = new[] { friend } });
  typeof(LiveChallenges).GetField("account", flags).SetValue(live, 5);
  var user = new Assets.Script.Models.User { id = 7, username = "QeQe1", avatar = "", userStatistics = new UserStatistics { level = 12, xp = 3400 } };
  nav.goToUserProfileScreen(user, false);
  // Show only the friend's profile screen (the player's own pages and the hub would otherwise cover it).
  var shown = nav.challengeUserProfileScreen.transform;
  foreach (Transform sibling in shown.parent) if (sibling != shown && sibling.gameObject.activeSelf) { Debug.Log("PROFILE_HIDE " + sibling.name); sibling.gameObject.SetActive(false); }
  for (var up = shown; up != null && up != canvas.transform; up = up.parent) { up.gameObject.SetActive(true); foreach (Transform sibling in up.parent) if (sibling != up && sibling.gameObject.activeSelf && up.parent != canvas.transform.parent) { if (up.parent == canvas.transform) { Debug.Log("CANVAS_HIDE " + sibling.name); sibling.gameObject.SetActive(false); } } }
  Canvas.ForceUpdateCanvases();
  FlowValidation.Save(canvas, "profile-room");
  Debug.Log("UI_REFRESH_PREVIEW_DONE");
 }
 public static void RunRoom() {
  Assets.Script.Constants.UserConstants.s_user = new Assets.Script.Models.User { id = 5 };
  EditorSceneManager.OpenScene("Assets/_Scenes/GameMenu.unity");
  var canvas = Resources.FindObjectsOfTypeAll<Canvas>().First(c => c.gameObject.scene.IsValid() && c.name == "Canvas");
  var area = canvas.gameObject.AddComponent<MobileSafeArea>(); area.Apply(new Rect(0, 102, 1179, 2277), 1179, 2556);
  foreach (var tutorial in canvas.GetComponentsInChildren<TutorialController>(true)) tutorial.DisableTutorialObjects(true);
  string state = "pending", left = "0";
  SprintAPI.EditorTransport = (path, body, ok, fail) => ok("{\"serverTime\":1,\"me\":5,\"otherId\":7,\"leftBy\":" + left + ",\"otherPresent\":true,\"messages\":[" +
   "{\"id\":1,\"from\":7,\"kind\":\"phrase\",\"code\":0,\"at\":1},{\"id\":2,\"from\":5,\"kind\":\"phrase\",\"code\":2,\"at\":2},{\"id\":3,\"from\":7,\"kind\":\"emoji\",\"code\":0,\"at\":3},{\"id\":4,\"from\":5,\"kind\":\"emoji\",\"code\":8,\"at\":4},{\"id\":5,\"from\":7,\"kind\":\"phrase\",\"code\":9,\"at\":5}]," +
   "\"proposal\":{\"from\":7,\"game\":\"Flash\",\"state\":\"" + state + "\"}}");
  LiveRoom.Open(null, canvas.transform, 7, "Edmond Laja");
  Canvas.ForceUpdateCanvases();
  FlowValidation.Save(canvas, "room");
  Debug.Log("UI_REFRESH_PREVIEW_DONE");
 }
}
