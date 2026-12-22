using System;
using System.Collections.Generic;
using System.Linq;
using Assets.Script.Constants;
using Assets.Script.Models;
using UnityEngine;
using UnityEngine.UI;

[Serializable] public class RoomMessage { public int id, from, code; public string kind; public long at; }
[Serializable] public class RoomProposal { public int from; public string game, state; }
[Serializable] public class RoomView { public long serverTime; public int me, otherId, leftBy; public bool otherPresent; public RoomMessage[] messages; public RoomProposal proposal; }
[Serializable] public class RoomWaiting { public int otherId; }
[Serializable] public class RoomList { public RoomWaiting[] rooms; }
[Serializable] public class RoomSay { public string kind; public int code; }
[Serializable] public class RoomPropose { public string game; }
[Serializable] public class RoomRespond { public bool accept; }

// The ready-made things two friends can say to each other in the live room. No free text, ever.
public static class RoomTalk {
 public static readonly string[] Phrases = { "Hi!", "Ready?", "Let's play!", "Good luck!", "One moment…", "Again?", "Nice one!", "GG", "Brain on!", "Neurons ready!", "Pick a game!", "Close one!", "Well played!", "Rematch?" };
 public static readonly string[] Games = { "Pairs", "Boxes", "Flash", "Chain" };
 // Memotopia's own pictures that move. The number is what is sent to the server (0-17).
 static readonly string[] EmotePaths = { "ImagesWithoutBackground/Artboard-28", "ImagesWithoutBackground/Artboard-76", "ImagesWithoutBackground/Artboard-30", "ImagesWithoutBackground/Artboard-90", "ImagesWithoutBackground/Artboard-94",
  "ImagesWithoutBackground/Artboard-98", "ImagesWithoutBackground/Artboard-13", "ImagesWithoutBackground/Artboard-51", "UiArt/emoji_crown", "UiArt/emoji_heart",
  "UiArt/emoji_smile", "UiArt/emoji_upside_down", "UiArt/emoji_blow_kiss", "UiArt/emoji_wink", "UiArt/emoji_heart_eyes", "UiArt/emoji_cool", "UiArt/emoji_cry", "UiArt/emoji_sleepy" };
 public static readonly string[] EmoteNames = { "Dumbbell", "Bulb", "Hourglass", "Ball", "Bell", "Balloon", "Cat", "Cherries", "Crown", "Heart",
  "Smile", "Upside down", "Blowing a kiss", "Wink", "Heart eyes", "Cool", "Crying", "Sleepy" };
 public static int EmoteCount { get { return EmotePaths.Length; } }
 public static Sprite EmoteSprite(int code) { return code >= 0 && code < EmotePaths.Length ? Resources.Load<Sprite>(EmotePaths[code]) : null; }
 public static string Phrase(int code) { return code >= 0 && code < Phrases.Length ? Phrases[code] : ""; }
}

// Moves a picture so it feels alive. The picture sits inside a fixed box and only this child is animated.
public sealed class EmoteAnim : MonoBehaviour {
 public int kind; private RectTransform rt; private Image image; private float start;
 void Awake() { rt = (RectTransform)transform; image = GetComponent<Image>(); start = Time.unscaledTime + UnityEngine.Random.value; }
 void OnDisable() { if (rt != null) { rt.anchoredPosition = Vector2.zero; rt.localScale = Vector3.one; rt.localRotation = Quaternion.identity; } }
 void Update() {
  float t = Time.unscaledTime - start, w = Mathf.Sin(t * 6f), a = Mathf.Abs(Mathf.Sin(t * 5f));
  Vector2 move = Vector2.zero; Vector3 scale = Vector3.one; float turn = 0f; Color tint = Color.white;
  switch (kind) {
   case 0: move.y = Mathf.Abs(Mathf.Sin(t * 7f)) * 14f; scale = new Vector3(1f - .06f * w, 1f + .12f * w, 1f); break;          // dumbbell pumps
   case 1: scale = Vector3.one * (1f + .10f * w); tint = Color.Lerp(Color.white, new Color(1f, .93f, .62f), (w + 1f) * .3f); break; // bulb glows
   case 2: { float p = Mathf.Repeat(t, 2f); turn = 180f * (Mathf.Floor(t / 2f) + Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((p - .8f) / .6f))); break; } // hourglass turns
   case 3: move.y = a * 34f; scale = new Vector3(1f + .1f * (1f - a), 1f - .14f * (1f - a), 1f); break;                              // ball bounces
   case 4: turn = 24f * Mathf.Sin(t * 9f) * (.5f + .5f * Mathf.Abs(Mathf.Sin(t * 1.7f))); break;                                   // bell rings
   case 5: move = new Vector2(7f * Mathf.Sin(t * 1.3f), 16f * Mathf.Sin(t * 2.2f)); scale = Vector3.one * (1f + .04f * Mathf.Sin(t * 2.2f)); break; // balloon floats
   case 6: turn = 12f * Mathf.Sin(t * 10f); scale = Vector3.one * (1f + .03f * Mathf.Sin(t * 5f)); break;                           // cat wiggles
   case 7: move.y = Mathf.Abs(Mathf.Sin(t * 8f)) * 20f; scale = new Vector3(1f + .05f * w, 1f - .06f * w, 1f); break;              // cherries bounce
   case 8: scale = new Vector3(Mathf.Cos(t * 3f), 1f + .05f * Mathf.Sin(t * 6f), 1f); tint = Color.Lerp(Color.white, new Color(1f, .96f, .75f), (Mathf.Sin(t * 8f) + 1f) * .25f); break; // crown spins
   case 10: move.y = Mathf.Abs(Mathf.Sin(t * 4f)) * 10f; scale = Vector3.one * (1f + .05f * w); break;                               // smile bobs
   case 11: turn = 9f * Mathf.Sin(t * 2.4f); move.y = 6f * Mathf.Sin(t * 4.8f); break;                                              // upside-down face rocks
   case 12: { float p = Mathf.Repeat(t, 1.6f); move.y = Mathf.Sin(Mathf.Clamp01(p / 1.1f) * Mathf.PI) * 18f; scale = Vector3.one * (1f + .08f * Mathf.Sin(Mathf.Clamp01(p / 1.1f) * Mathf.PI)); break; } // sends a kiss
   case 13: turn = 7f * Mathf.Sin(t * 5f); scale = Vector3.one * (1f + .04f * Mathf.Abs(w)); break;                                  // wink tilts
   case 14: scale = Vector3.one * (1f + .12f * Mathf.Pow(Mathf.Abs(Mathf.Sin(t * 5f)), 4f)); break;                                 // heart eyes pulse
   case 15: move.y = 8f * Mathf.Sin(t * 3f); turn = 5f * Mathf.Sin(t * 3f); break;                                                  // cool nods
   case 16: move.y = 5f * Mathf.Sin(t * 14f); scale = new Vector3(1f, 1f + .03f * Mathf.Sin(t * 7f), 1f); break;                    // crying shakes
   case 17: scale = Vector3.one * (1f + .07f * Mathf.Sin(t * 1.8f)); move.y = 4f * Mathf.Sin(t * 1.8f); break;                      // sleepy breathes
   default: scale = Vector3.one * (1f + .16f * Mathf.Pow(Mathf.Abs(Mathf.Sin(t * 4f)), 6f)); break;                                // heart beats
  }
  rt.anchoredPosition = move; rt.localScale = scale; rt.localRotation = Quaternion.Euler(0, 0, turn); if (image != null) image.color = tint;
 }
}

// A small room two friends can step into before a live challenge: ready-made words, moving pictures, a game to propose, and a clear Leave.
public sealed class LiveRoom : MonoBehaviour {
 public static LiveRoom Current { get; private set; }
 public bool IsOpen { get { return panel != null; } }
 private SprintAPI api; private ChallengeNavigation navigation; private GameObject panel, chooser; private Transform messageContent, proposalHost;
 private Text title, status; private int friendId, lastId; private string friendName; private float pollAt, sayAt; private bool busy, first, finished, started, ended;
 private RoomView view; private string shownProposal = "";
 private static readonly Color Paper = new Color32(246, 243, 252, 255), Muted = new Color32(102, 94, 119, 255), Mine = new Color32(214, 238, 247, 255);

 // onStart is set for a live challenge: the room is then the place the two players meet first, and "Start the challenge" calls it.
 private Action onStart; private string battleGame;
 // The room stays the base while games are played: SessionId is the friend we are in a room with (0 = none). The room is shown again after each game.
 public static int SessionId; public static string SessionName = "";
 public static bool InSession { get { return SessionId != 0; } }
 public static bool PlayedGame; public static float HiddenAt;   // the room is shown again after a game (or a few seconds after it was hidden by something else, e.g. an invitation)
 // The accepted question has been played (or is stale): it never starts a game again, however often the room is entered. A new question clears it.
 public static bool Consumed;
 public static bool ShouldReturn { get { return InSession && (PlayedGame || Time.unscaledTime - HiddenAt > 4f); } }
 private int waitBattle; private SprintAPI resultApi; private float resultAt;
 private bool leftWhilePlaying, ignoreAccepted; private string lastResult = ""; private float keepAt, startedAt = -100f;
 public static void Resume(ChallengeNavigation navigation, Transform root) {
  if (!InSession || Current == null) return;
  bool left = Current.leftWhilePlaying; Current.leftWhilePlaying = false;
  Current.Begin(navigation, root, SessionId, SessionName, true, left);
  Current.onStart = null; Current.battleGame = null; Current.shownProposal = ""; Current.Proposal();
 }
 public static void Open(ChallengeNavigation navigation, Transform root, int id, string name, Action onStart = null, string game = null) {
  if (Current == null) {
   var host = new GameObject("Live Room"); if (Application.isPlaying) DontDestroyOnLoad(host);
   Current = host.AddComponent<LiveRoom>(); Current.api = host.AddComponent<SprintAPI>(); Current.api.route = "/live-room";
  }
  Current.Begin(navigation, root, id, name);
  Current.onStart = onStart; Current.battleGame = game; Current.shownProposal = ""; Current.Proposal();
 }
 // Lets the Online panel know without a request which friend rooms are waiting (see LiveChallenges).
 public static void Waiting(Action<RoomList> done, SprintAPI source) { source.Request<RoomList>("", null, done, error => { }); }

 private static string ResultText(string friend) {
  var b = SprintLobby.Latest; if (b == null || !b.done) return ""; int me = GameManager.AchievementUserId;
  return b.winner == 0 ? "Last game: a draw" : b.winner == me ? "Last game: you won!" : "Last game: " + friend + " won";
 }
 private void Begin(ChallengeNavigation nav, Transform root, int id, string name, bool resume = false, bool alreadyLeft = false) {
  Close(); PlayedGame = false; SessionId = id; SessionName = string.IsNullOrEmpty(name) ? "Friend" : name; navigation = nav; friendId = id; friendName = string.IsNullOrEmpty(name) ? "Friend" : name; lastId = 0; first = true; finished = started = ended = false; view = null; shownProposal = ""; pollAt = 0; startedAt = -100f; ignoreAccepted = resume; if (resume) started = true; lastResult = resume ? ResultText(string.IsNullOrEmpty(name) ? "Friend" : name) : "";
  waitBattle = 0; var lb = SprintLobby.Latest;
  if (resume && lb != null && !lb.done) { waitBattle = lb.id; lastResult = "Waiting for the result…"; }
  panel = ChainGame.Panel(root, "Live room", Vector2.zero, Vector2.one, Color.white);
  SprintUi.Back(panel.transform, Leave);
  title = ChainGame.Label(panel.transform, friendName, new Vector2(.2f, .91f), new Vector2(.8f, .98f), 38, TrainingHubLayout.MemoryTone); title.fontStyle = FontStyle.Bold;
  status = ChainGame.Label(panel.transform, "Connecting…", new Vector2(.08f, .865f), new Vector2(.92f, .905f), 26, Muted);
  var messages = SprintUi.Scroll(panel.transform, "Messages", new Vector2(.05f, .52f), new Vector2(.95f, .855f)); messages.vertical = false; messageContent = messages.content;
  var fitter = messageContent.GetComponent<ContentSizeFitter>(); if (fitter != null) { if (Application.isPlaying) Destroy(fitter); else DestroyImmediate(fitter); }
  var box = (RectTransform)messageContent; box.anchorMin = Vector2.zero; box.anchorMax = Vector2.one; box.pivot = new Vector2(.5f, .5f); box.offsetMin = box.offsetMax = Vector2.zero;
  messageContent.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.LowerCenter;
  var host = ChainGame.Panel(panel.transform, "Game bar", new Vector2(.05f, .395f), new Vector2(.95f, .515f), Color.clear); proposalHost = host.transform;
  BuildEmotes(); BuildPhrases(); Proposal();
  if (alreadyLeft) { ended = true; status.text = friendName + " has left the room"; status.color = new Color32(234, 24, 100, 255); SessionId = 0; DimTalk(); Proposal(); return; }
  busy = true;
  Action enter = () => api.Request<RoomView>("/" + friendId + "/enter", "{}", v => { busy = false; Apply(v); }, e => { busy = false; Fail(e); });
  // Coming back after a game: carry on in the same room if it is still there, otherwise a new empty one opens.
  if (resume) api.Request<RoomView>("/" + friendId, null, v => { busy = false; Apply(v); }, error => enter()); else enter();
 }

 private void BuildEmotes() {
  // 18 pictures, two per row, in a list that scrolls up and down.
  var content = SprintUi.Scroll(panel.transform, "Pictures", new Vector2(.03f, .04f), new Vector2(.47f, .39f)).content;
  Transform area = null;
  for (int i = 0; i < RoomTalk.EmoteCount; i++) {
   int code = i, col = i % 2;
   if (col == 0) { var line = ChainGame.Panel(content, "Picture row", Vector2.zero, Vector2.one, Color.clear); line.GetComponent<Image>().raycastTarget = false; line.AddComponent<LayoutElement>().preferredHeight = 118; area = line.transform; }
   var cell = ChainGame.Panel(area, "Picture " + RoomTalk.EmoteNames[i], new Vector2(col * .5f + .01f, .01f), new Vector2((col + 1) * .5f - .01f, .99f), Paper);
   SprintUi.Edges(cell.GetComponent<Image>()); cell.GetComponent<Image>().sprite = SprintUi.Pill(); cell.GetComponent<Image>().pixelsPerUnitMultiplier = .9f;
   var button = cell.AddComponent<Button>(); button.targetGraphic = cell.GetComponent<Image>(); button.transition = Selectable.Transition.None; button.onClick.AddListener(() => Say("emoji", code));
   var picture = ChainGame.Panel(cell.transform, "Moving picture", new Vector2(.04f, .04f), new Vector2(.96f, .96f), Color.white);
   var image = picture.GetComponent<Image>(); image.sprite = RoomTalk.EmoteSprite(i); image.preserveAspect = true; image.raycastTarget = false; picture.AddComponent<EmoteAnim>().kind = i;
  }
 }
 private void BuildPhrases() {
  var content = SprintUi.Scroll(panel.transform, "Words", new Vector2(.5f, .04f), new Vector2(.97f, .39f)).content;
  for (int i = 0; i < RoomTalk.Phrases.Length; i++) {
   int code = i; var button = SprintUi.Button(content, RoomTalk.Phrases[i], Vector2.zero, Vector2.one, () => Say("phrase", code));
   button.gameObject.AddComponent<LayoutElement>().preferredHeight = 84; foreach (var label in button.GetComponentsInChildren<Text>()) { label.fontSize = 30; label.resizeTextMaxSize = 30; }
  }
 }

 // The friend has left: words and pictures are greyed out, nothing more can be sent or proposed.
 private void DimTalk() {
  if (panel == null) return;
  foreach (var name in new[] { "Pictures", "Words" }) {
   var part = panel.transform.Find(name); if (part == null) continue;
   var group = part.GetComponent<CanvasGroup>(); if (group == null) group = part.gameObject.AddComponent<CanvasGroup>(); group.alpha = .38f; group.interactable = false; group.blocksRaycasts = false;
  }
 }
 private void Update() {
  if (panel == null) { KeepAlive(); return; }
  if (SprintRuntime.Active) { PlayedGame = InSession; Consumed = true; Close(); return; }
  if (Input.GetKeyDown(KeyCode.Escape)) { Leave(); return; }
  WaitForResult();
  if (!busy && !ended && Time.unscaledTime >= pollAt) {
   pollAt = Time.unscaledTime + 1.5f; busy = true;
   api.Request<RoomView>("/" + friendId, null, v => { busy = false; Apply(v); }, error => { busy = false; Fail(error); });
  }
 }
 // The friend has not finished yet: ask for the result every two seconds and show it as soon as it is there.
 private void WaitForResult() {
  if (waitBattle == 0 || Time.unscaledTime < resultAt) return;
  resultAt = Time.unscaledTime + 2f; if (resultApi == null) resultApi = gameObject.AddComponent<SprintAPI>(); int id = waitBattle;
  resultApi.Request<SprintBattleView>("/" + id, null, b => {
   if (b == null || !b.done || waitBattle != id) return;
   SprintLobby.Latest = b; waitBattle = 0; lastResult = ResultText(friendName); shownProposal = ""; Proposal();
  }, error => { });
 }
 // While a game is played the room is not shown, but we stay in it so the friend sees us as present.
 private void KeepAlive() {
  if (InSession && SprintRuntime.Active) PlayedGame = true;  if (!InSession || busy || leftWhilePlaying || Time.unscaledTime < keepAt) return;
  keepAt = Time.unscaledTime + 4f; busy = true; int id = SessionId;
  api.Request<RoomView>("/" + id, null, v => { busy = false; if (v != null && v.leftBy != 0 && v.leftBy != v.me && InSession) leftWhilePlaying = true; }, error => { busy = false; });
 }
 private void Fail(string error) { if (status != null) status.text = error; }

 private void Say(string kind, int code) {
  if (ended || Time.unscaledTime < sayAt) return; sayAt = Time.unscaledTime + 1f;
  api.Request<RoomView>("/" + friendId + "/say", JsonUtility.ToJson(new RoomSay { kind = kind, code = code }), v => { pollAt = 0; Apply(v); }, Fail);
 }

 private void Apply(RoomView v) {
  if (panel == null || v == null) return; view = v;
  if (v.leftBy != 0 && v.leftBy != v.me) { ended = true; status.text = friendName + " has left the room"; status.color = new Color32(234, 24, 100, 255); SessionId = 0; DimTalk(); }
  else status.text = v.otherPresent ? friendName + " is here" : friendName + " is not here yet - you can wait";
  if (!ended) status.color = v.otherPresent ? (Color)new Color32(46, 150, 90, 255) : Muted;
  foreach (var m in v.messages ?? new RoomMessage[0]) { if (m.id <= lastId) continue; lastId = m.id; AddMessage(m); }
  var p = v.proposal;
  // Seen for the first time when the room is entered: an accepted question that old was played (or abandoned) before, so it must not start the game again.
  if (first && p != null && p.state == "accepted") Consumed = true;
  if (p != null && p.state == "pending") { ignoreAccepted = false; started = false; startedAt = -100f; Consumed = false; }   // a new question: an old accepted one no longer counts
  first = false;
  if (p != null && p.state == "accepted" && startedAt < 0f && !ignoreAccepted && !Consumed) startedAt = Time.unscaledTime;
  Proposal();
  if (onStart == null && p != null && p.state == "accepted" && !string.IsNullOrEmpty(p.game) && p.from == v.me && !started && !Consumed) { started = true; StartGame(p.game); }
 }

 private void AddMessage(RoomMessage m) {
  bool me = m.from == (view == null ? 0 : view.me);
  var row = ChainGame.Panel(messageContent, "Message", Vector2.zero, Vector2.one, Color.clear); row.AddComponent<LayoutElement>().preferredHeight = m.kind == "emoji" ? 112 : 84;
  var bubble = ChainGame.Panel(row.transform, "Bubble", new Vector2(me ? (m.kind == "emoji" ? .70f : .38f) : .02f, .04f), new Vector2(me ? .98f : (m.kind == "emoji" ? .30f : .62f), .96f), me ? Mine : Paper); SprintUi.Edges(bubble.GetComponent<Image>()); bubble.GetComponent<Image>().sprite = SprintUi.Pill(); bubble.GetComponent<Image>().pixelsPerUnitMultiplier = .8f;
  if (m.kind == "emoji") {
   var pic = ChainGame.Panel(bubble.transform, "Moving picture", new Vector2(.08f, .06f), new Vector2(.92f, .94f), Color.white); var image = pic.GetComponent<Image>();
   image.sprite = RoomTalk.EmoteSprite(m.code); image.preserveAspect = true; image.raycastTarget = false; pic.AddComponent<EmoteAnim>().kind = m.code;
  } else { var text = ChainGame.Label(bubble.transform, RoomTalk.Phrase(m.code), new Vector2(.05f, 0), new Vector2(.95f, 1), 32, ChainGame.Ink); text.fontStyle = FontStyle.Bold; }
  // Destroy only happens at the end of the frame, so the old row must leave the list first or this loop would never end.
  while (messageContent.childCount > 6) { var old = messageContent.GetChild(0); old.SetParent(null, false); old.gameObject.SetActive(false); if (Application.isPlaying) Destroy(old.gameObject); else DestroyImmediate(old.gameObject); }   // newest at the bottom, older ones fall off the top
 }

 private void Proposal() {
  if (proposalHost == null) return;
  var p = view == null ? null : view.proposal; bool has = p != null && !string.IsNullOrEmpty(p.game); int me = view == null ? 0 : view.me;
  bool here = view != null && view.otherPresent;
  bool starting = has && p.state == "accepted" && !Consumed && Time.unscaledTime - startedAt < 30f;   // the game is on its way: no game buttons meanwhile
  string key = onStart != null ? "battle|" + ended + "|" + here : ended + "|" + (has ? p.from + p.game + p.state : "none") + "|" + lastResult + "|" + starting; if (key == shownProposal) return; shownProposal = key;
  for (int i = proposalHost.childCount - 1; i >= 0; i--) { var old = proposalHost.GetChild(i).gameObject; old.SetActive(false); Destroy(old); }
  if (onStart != null) {   // live challenge: say hi first, then start together
   string head = string.IsNullOrEmpty(battleGame) ? "Live challenge" : "Live challenge · " + battleGame;
   if (ended) ChainGame.Label(proposalHost, friendName + " has left. You can still open the challenge.", new Vector2(0, .58f), Vector2.one, 24, Muted);
   else ChainGame.Label(proposalHost, here ? head : "Waiting for " + friendName + " to join…", new Vector2(0, .58f), Vector2.one, 28, ChainGame.Ink).fontStyle = FontStyle.Bold;
   if (here || ended) { var go = SprintUi.Button(proposalHost, ended ? "Open the challenge" : "Start the challenge", new Vector2(.08f, 0), new Vector2(.92f, .55f), StartBattle); go.image.color = TrainingHubLayout.MemoryTone; foreach (var l in go.GetComponentsInChildren<Text>()) l.color = Color.white; }
   return;
  }
  if (ended) { ChainGame.Label(proposalHost, "Tap the arrow to go back.", Vector2.zero, Vector2.one, 26, Muted); return; }
  if (has && p.state == "pending" && p.from != me) {
   ChainGame.Label(proposalHost, friendName + " wants to play " + p.game, new Vector2(0, .5f), Vector2.one, 28, ChainGame.Ink).fontStyle = FontStyle.Bold;
   var yes = SprintUi.Button(proposalHost, "Play", new Vector2(.12f, 0), new Vector2(.48f, .46f), () => Respond(true)); yes.image.color = TrainingHubLayout.MemoryTone; foreach (var l in yes.GetComponentsInChildren<Text>()) l.color = Color.white;
   var no = SprintUi.Button(proposalHost, "Decline", new Vector2(.52f, 0), new Vector2(.88f, .46f), () => Respond(false));
   foreach (var b in new[] { yes, no }) foreach (var l in b.GetComponentsInChildren<Text>()) { l.resizeTextForBestFit = false; l.fontSize = 24; }
  } else if (has && p.state == "pending") {
   ChainGame.Label(proposalHost, "Waiting for " + friendName + " to answer: " + p.game, Vector2.zero, Vector2.one, 26, ChainGame.Ink);
  } else if (starting) {
   ChainGame.Label(proposalHost, p.from == me ? "Starting " + p.game + "…" : "Accepted. " + friendName + " is starting " + p.game + "…", Vector2.zero, Vector2.one, 26, ChainGame.Ink);
  } else {
   string hint = has && p.state == "declined" && p.from == me ? friendName + " said no. Pick another game?" : !string.IsNullOrEmpty(lastResult) ? lastResult + (lastResult.EndsWith("…") ? "" : " Another game?") : "Pick a game to play together";
   ChainGame.Label(proposalHost, hint, new Vector2(0, .62f), Vector2.one, 24, Muted);
   const float w = .155f, gap = .05f; float x0 = (1f - (4 * w + 3 * gap)) / 2f;
   for (int i = 0; i < RoomTalk.Games.Length; i++) {   // square tiles in the games' own colours, like the game cards everywhere else
    string game = RoomTalk.Games[i];
    var chip = SprintUi.Button(proposalHost, game, new Vector2(x0 + i * (w + gap), 0), new Vector2(x0 + i * (w + gap) + w, .54f), () => Propose(game));
    foreach (var l in chip.GetComponentsInChildren<Text>()) { l.resizeTextForBestFit = false; l.fontSize = 24; l.text = ""; }   // the game's own icon instead of its name
    chip.image.sprite = UiArt.Soft(); chip.image.type = Image.Type.Sliced; chip.image.pixelsPerUnitMultiplier = 2.6f;
    chip.image.color = TrainingHubLayout.GameTone(i);   // Pairs, Boxes, Flash, Chain: same order as the game cards
    var icon = UiArt.IconImage(chip.transform, "memory_" + game.ToLowerInvariant(), new Vector2(.14f, .06f), new Vector2(.86f, .94f));
    if (!icon.enabled) foreach (var l in chip.GetComponentsInChildren<Text>()) l.text = game;   // no icon found: keep the name
   }
  }
 }
 private void Choose() {
  if (ended || chooser != null) return;
  chooser = ChainGame.Panel(panel.transform, "Choose a game", new Vector2(.08f, .20f), new Vector2(.92f, .80f), Color.white); SprintUi.Edges(chooser.GetComponent<Image>()); chooser.AddComponent<Outline>().effectColor = new Color32(214, 208, 232, 255);
  ChainGame.Label(chooser.transform, "Which game?", new Vector2(.1f, .88f), new Vector2(.9f, .98f), 34, TrainingHubLayout.MemoryTone).fontStyle = FontStyle.Bold;
  for (int i = 0; i < RoomTalk.Games.Length; i++) {
   string game = RoomTalk.Games[i];
   SprintUi.Button(chooser.transform, game, new Vector2(.1f, .72f - i * .15f), new Vector2(.9f, .85f - i * .15f), () => { CloseChooser(); Propose(game); });
  }
  SprintUi.Button(chooser.transform, "Cancel", new Vector2(.3f, .03f), new Vector2(.7f, .12f), CloseChooser);
 }
 private void CloseChooser() { if (chooser != null) { chooser.SetActive(false); Destroy(chooser); chooser = null; } }
 private void Propose(string game) { lastResult = ""; api.Request<RoomView>("/" + friendId + "/propose", JsonUtility.ToJson(new RoomPropose { game = game }), v => { pollAt = 0; Apply(v); }, Fail); }
 private void Respond(bool accept) { api.Request<RoomView>("/" + friendId + "/respond", JsonUtility.ToJson(new RoomRespond { accept = accept }), v => { pollAt = 0; Apply(v); }, Fail); }

 private void StartBattle() { var go = onStart; onStart = null; Close(); HiddenAt = float.MaxValue; if (go != null) go(); }   // the challenge screen is shown now: no timeout

 private void StartGame(string game) {
  var navigationRef = navigation; int id = friendId; string name = friendName;
  // The room stays on screen until the game itself opens (Update closes it then), so the screen underneath (e.g. the friend's profile) never flashes by.
  if (navigationRef == null) return;
  SprintLobby.FromRoom = true;   // the challenge is made from the room: no extra screen, both start by themselves
  UserConstants.s_challengeUser = new User { id = id, username = name };
  navigationRef.ChooseGameAndLevel(game, 6);   // Easy: pictures only (Medium 12 adds words, Hard 18 numbers); a game from the room used to start on Medium by mistake
 }

 private void Leave() {
  if (panel == null) return; int id = friendId; bool announce = !ended; SessionId = 0; leftWhilePlaying = false; SprintLobby.Latest = null;
  if (announce) api.Request<RoomView>("/" + id + "/leave", "{}", v => { }, error => { });
  Close();
 }
 public void Close() { HiddenAt = Time.unscaledTime; CloseChooser(); if (panel != null) { panel.SetActive(false); Destroy(panel); } panel = null; messageContent = proposalHost = null; busy = false; }
 void OnDestroy() { if (Current == this) Current = null; }
}
