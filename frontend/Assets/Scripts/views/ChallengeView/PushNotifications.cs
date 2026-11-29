using System;
using System.Collections;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Assets.Script.Constants;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Separate from gameplay and presence visibility. No permission prompt is shown on first launch.
public sealed class PushNotifications : MonoBehaviour
{
    [Serializable] private sealed class NativeState { public string permission, token, environment; public bool open; }
    [Serializable] private sealed class Registration {
        public string installation, proof, token, platform, environment;
        public long revision; public bool foreground;
    }
    private static PushNotifications instance;
    public static void Attach() { Instance.RefreshNative(); }
    public static void Logout() { if (instance != null) instance.SignOut(); }
    private const string IdKey = "push.installation", ProofKey = "push.proof", RevisionKey = "push.revision", RevokeKey = "push.revoke";
    private NativeState native = new NativeState { permission = "unknown", token = "", environment = "production" };
    private int account; private long revision; private float pollAt, syncAt; private bool focused = true, paused, sending, pendingOpen, prepared;
    private GameObject panel; private Transform panelRoot; private bool settingsPage;
    private string choiceKey { get { return "push.choice." + account; } }
    private bool WantsNotifications { get { return account > 0 && PlayerPrefs.GetInt(choiceKey, 0) == 1; } }
    public static PushNotifications Instance {
        get {
            if (instance == null) { var go = new GameObject("Push notifications"); instance = go.AddComponent<PushNotifications>(); DontDestroyOnLoad(go); }
            return instance;
        }
    }
    private void Awake() {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
        if (!PlayerPrefs.HasKey(IdKey)) PlayerPrefs.SetString(IdKey, Guid.NewGuid().ToString());
        if (!PlayerPrefs.HasKey(ProofKey)) PlayerPrefs.SetString(ProofKey, Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N"));
        long.TryParse(PlayerPrefs.GetString(RevisionKey, "0"), out revision); PlayerPrefs.Save();
        native = ReadNative(); pendingOpen = native.open;
    }
    private long NextRevision() { revision++; PlayerPrefs.SetString(RevisionKey, revision.ToString(System.Globalization.CultureInfo.InvariantCulture)); PlayerPrefs.Save(); return revision; }
    private Registration Binding() {
        return new Registration { installation = PlayerPrefs.GetString(IdKey), proof = PlayerPrefs.GetString(ProofKey), revision = revision,
            token = native.token, platform = Application.platform == RuntimePlatform.IPhonePlayer ? "ios" : "android", environment = native.environment,
            foreground = focused && !paused };
    }
    private void Update() {
        int current = string.IsNullOrEmpty(PlayerPrefs.GetString("token")) ? 0 : GameManager.AchievementUserId;
        if (current != account) {
            if (account > 0) { Revoke(); pendingOpen = false; }
            account = current; NextRevision(); NativeBinding(); syncAt = 0; Close();
        }
        if (Time.unscaledTime >= pollAt) {
            pollAt = Time.unscaledTime + 1;
            var previous = native.permission;
            var oldToken = native.token;
            native = ReadNative(); pendingOpen |= native.open;
            if (native.permission != previous || native.token != oldToken) {
                if (native.permission == "denied" && previous == "allowed" && account > 0) Revoke();
                if ((native.token != oldToken && !string.IsNullOrEmpty(native.token)) || (native.permission == "allowed" && previous != "allowed")) { NextRevision(); NativeBinding(); }
                syncAt = 0; if (panel != null && settingsPage) Render();
            }
        }
        bool mobile = Application.platform == RuntimePlatform.IPhonePlayer || Application.platform == RuntimePlatform.Android;
        if (mobile && !sending && Time.unscaledTime >= syncAt) {
            syncAt = Time.unscaledTime + 15;
            if (PlayerPrefs.HasKey(RevokeKey)) StartCoroutine(RevokePending());
            else if (WantsNotifications && native.permission == "allowed" && !string.IsNullOrEmpty(native.token)) StartCoroutine(Register());
        }
        if (pendingOpen && account > 0 && SceneManager.GetActiveScene().name == SceneName.s_gameMenu && !SprintRuntime.Active &&
            !FindObjectsOfType<SagaPage>().Any(value => value.IsOpen) && !FindObjectsOfType<FocusGame>().Any(value => value.IsOpen) &&
            !FindObjectsOfType<SaysGame>().Any(value => value.IsOpen) && !FindObjectsOfType<TrainingMemoryGame>().Any(value => value.IsOpen)) {
            var menu = FindObjectOfType<MenuNavigation>(); var navigation = FindObjectOfType<ChallengeNavigation>();
            if (menu != null && navigation != null) { pendingOpen = false; menu.GoToChallengeHome(); SprintLobby.Attach(navigation).Open(); }
        }
    }
    public void SignOut() { if (account > 0) Revoke(); account = 0; pendingOpen = false; NativeBinding(); Close(); }
    private void Revoke() {
        NextRevision(); var revoked = Binding(); revoked.token = ""; PlayerPrefs.SetString(RevokeKey, JsonUtility.ToJson(revoked)); PlayerPrefs.Save();
        NativeSet(false); syncAt = 0;
    }
    private void NativeBinding() { NativeSet(WantsNotifications && native.permission != "denied"); }
    private void OnApplicationPause(bool value) { paused = value; LeaseChanged(); }
    private void OnApplicationFocus(bool value) { focused = value; LeaseChanged(); }
    private void LeaseChanged() { pollAt = syncAt = 0; NativeBinding(); if (focused && !paused) RefreshNative(); }
    private IEnumerator Register() {
        sending = true; string auth = PlayerPrefs.GetString("token"); var binding = Binding(); int owner = account;
        if (!prepared) {
            var preparation = Binding(); preparation.token = "";
            using (var request = Post("prepare",JsonUtility.ToJson(preparation),auth)) {
                yield return request.SendWebRequest();
                prepared = !request.isNetworkError && !request.isHttpError;
            }
        }
        // Reserve an authenticated, token-free installation first. An anonymous revocation can never create rows.
        // If logout won the race while preparing, no provider token is ever registered for that old session.
        if (!prepared || account != owner || revision != binding.revision || PlayerPrefs.GetString("token") != auth || !WantsNotifications) { sending = false; yield break; }
        using (var request = Post("register", JsonUtility.ToJson(binding), auth)) {
            yield return request.SendWebRequest();
            if (request.responseCode == 409) prepared = false;
            // No account/session fields are restored from this response.
        }
        sending = false;
    }
    private IEnumerator RevokePending() {
        sending = true; string body = PlayerPrefs.GetString(RevokeKey);
        using (var request = Post("unregister", body, "")) {
            yield return request.SendWebRequest();
            if (!request.isNetworkError && !request.isHttpError && PlayerPrefs.GetString(RevokeKey) == body) { PlayerPrefs.DeleteKey(RevokeKey); PlayerPrefs.Save(); syncAt = 0; }
        }
        sending = false;
    }
    private static UnityWebRequest Post(string action, string body, string auth) {
        string root = new Uri(new APIConstants().GetUserRoute).GetLeftPart(UriPartial.Authority);
        var request = new UnityWebRequest(root + "/push/" + action, "POST");
        request.downloadHandler = new DownloadHandlerBuffer(); request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
        request.SetRequestHeader("Content-Type", "application/json"); if (!string.IsNullOrEmpty(auth)) request.SetRequestHeader("Authorization", auth);
        request.timeout = 10; return request;
    }
    public void AfterChallenge(Transform root) {
        if (account <= 0 || root == null || PlayerPrefs.GetInt(choiceKey, 0) != 0 || panel != null) return;
        panelRoot = root; settingsPage = false; Show();
    }
    public void Open(Transform root) { panelRoot = root; settingsPage = true; Show(); }
    private void Show() { Close(); panel = ChainGame.Panel(panelRoot, "Challenge notifications", Vector2.zero, Vector2.one, Color.white); Render(); }
    private void Render() {
        for (int i = panel.transform.childCount - 1; i >= 0; i--) { var child = panel.transform.GetChild(i).gameObject; child.SetActive(false); Destroy(child); }
        SprintUi.Back(panel.transform, Close);
        ChainGame.Label(panel.transform, "CHALLENGE NOTIFICATIONS", new Vector2(.08f,.82f), new Vector2(.92f,.91f), 34, TrainingHubLayout.MemoryTone).fontStyle = FontStyle.Bold;
        string status = WantsNotifications && native.permission == "allowed" ? "On" : native.permission == "denied" ? "Off in phone settings" : "Off";
        ChainGame.Label(panel.transform, settingsPage ? status : "Your challenge is on its way!", new Vector2(.08f,.68f), new Vector2(.92f,.78f), 30, ChainGame.Ink);
        ChainGame.Label(panel.transform, "Get a notification when a challenge arrives or someone answers you.\nYou can change this here at any time.", new Vector2(.1f,.46f), new Vector2(.9f,.67f), 27, ChainGame.Ink);
        if (WantsNotifications && native.permission == "allowed") SprintUi.Button(panel.transform, "Turn off", new Vector2(.12f,.29f), new Vector2(.88f,.39f), Disable);
        else SprintUi.Button(panel.transform, native.permission == "denied" ? "Open phone settings" : "Enable notifications", new Vector2(.12f,.29f), new Vector2(.88f,.39f), Enable);
        SprintUi.Button(panel.transform, settingsPage ? "Done" : "Not now", new Vector2(.12f,.15f), new Vector2(.88f,.25f), () => {
            if (!settingsPage && account > 0) { PlayerPrefs.SetInt(choiceKey,-1); PlayerPrefs.Save(); } Close();
        });
    }
    private void Enable() { PlayerPrefs.SetInt(choiceKey,1); NextRevision(); NativeBinding(); if (native.permission == "denied") OpenNativeSettings(); else RequestNative(); syncAt = pollAt = 0; Close(); }
    private void Disable() { PlayerPrefs.SetInt(choiceKey,-1); Revoke(); NativeBinding(); Close(); }
    private void Close() { if (panel != null) { panel.SetActive(false); Destroy(panel); } panel = null; }

#if UNITY_IOS && !UNITY_EDITOR
    [DllImport("__Internal")] private static extern void MemotopiaPushSetEnabled([MarshalAs(UnmanagedType.I1)] bool value);
    [DllImport("__Internal")] private static extern void MemotopiaPushRequestPermission();
    [DllImport("__Internal")] private static extern void MemotopiaPushOpenSettings();
    [DllImport("__Internal")] private static extern void MemotopiaPushRefresh();
    [DllImport("__Internal")] private static extern IntPtr MemotopiaPushState();
    [DllImport("__Internal")] private static extern void MemotopiaPushFree(IntPtr value);
#endif
    private NativeState ReadNative() {
        try {
#if UNITY_IOS && !UNITY_EDITOR
            IntPtr pointer = MemotopiaPushState(); try { return JsonUtility.FromJson<NativeState>(Marshal.PtrToStringAnsi(pointer)); } finally { MemotopiaPushFree(pointer); }
#elif UNITY_ANDROID && !UNITY_EDITOR
            using (var bridge = new AndroidJavaClass("com.memotopia.push.PushBridge")) using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer")) using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity")) return JsonUtility.FromJson<NativeState>(bridge.CallStatic<string>("state", activity));
#endif
        } catch (Exception) { }
        return new NativeState { permission = "unavailable", token = "", environment = "production" };
    }
    private void NativeSet(bool value) {
#if UNITY_IOS && !UNITY_EDITOR
        MemotopiaPushSetEnabled(value);
#elif UNITY_ANDROID && !UNITY_EDITOR
        AndroidCall("binding", value, revision, focused && !paused);
#endif
    }
    private void RequestNative() {
#if UNITY_IOS && !UNITY_EDITOR
        MemotopiaPushRequestPermission();
#elif UNITY_ANDROID && !UNITY_EDITOR
        AndroidCall("requestPermission");
#endif
    }
    private void RefreshNative() {
#if UNITY_IOS && !UNITY_EDITOR
        MemotopiaPushRefresh();
#endif
    }
    private void OpenNativeSettings() {
#if UNITY_IOS && !UNITY_EDITOR
        MemotopiaPushOpenSettings();
#elif UNITY_ANDROID && !UNITY_EDITOR
        AndroidCall("openSettings");
#endif
    }
#if UNITY_ANDROID && !UNITY_EDITOR
    private static void AndroidCall(string method, params object[] args) {
        try { using (var bridge = new AndroidJavaClass("com.memotopia.push.PushBridge")) using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer")) using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity")) {
            var values = new object[args.Length+1]; values[0] = activity; Array.Copy(args,0,values,1,args.Length); bridge.CallStatic(method,values);
        } } catch (Exception) { }
    }
#endif
}
