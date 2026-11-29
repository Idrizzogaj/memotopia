package com.memotopia.push;

import android.Manifest;
import android.app.Activity;
import android.app.NotificationChannel;
import android.app.NotificationManager;
import android.content.Context;
import android.content.Intent;
import android.content.SharedPreferences;
import android.content.pm.PackageManager;
import android.os.Build;
import android.provider.Settings;
import android.net.Uri;
import com.google.firebase.FirebaseApp;
import com.google.firebase.messaging.FirebaseMessaging;
import org.json.JSONObject;

public final class PushBridge {
    static final String CHANNEL = "memotopia_challenges";
    static volatile boolean foreground = false;
    static SharedPreferences preferences(Context context) { return context.getSharedPreferences("memotopia_push", Context.MODE_PRIVATE); }
    static boolean allowed(Context context) {
        NotificationManager manager = (NotificationManager) context.getSystemService(Context.NOTIFICATION_SERVICE);
        return (Build.VERSION.SDK_INT < 33 || context.checkSelfPermission(Manifest.permission.POST_NOTIFICATIONS) == PackageManager.PERMISSION_GRANTED)
            && (Build.VERSION.SDK_INT < 24 || manager.areNotificationsEnabled());
    }
    static void channel(Context context) {
        if (Build.VERSION.SDK_INT >= 26) {
            NotificationChannel channel = new NotificationChannel(CHANNEL, "Challenges", NotificationManager.IMPORTANCE_DEFAULT);
            channel.setDescription("New challenges and challenge replies");
            ((NotificationManager) context.getSystemService(Context.NOTIFICATION_SERVICE)).createNotificationChannel(channel);
        }
    }
    public static void binding(Activity activity, boolean enabled, long revision, boolean active) {
        foreground = active;
        SharedPreferences prefs = preferences(activity);
        prefs.edit().putBoolean("enabled", enabled).putLong("binding", revision).apply();
        if (!enabled) ((NotificationManager) activity.getSystemService(Context.NOTIFICATION_SERVICE)).cancelAll();
        else refreshToken(activity);
    }
    private static void refreshToken(Context context) {
        try {
            if (FirebaseApp.getApps(context).isEmpty() && FirebaseApp.initializeApp(context) == null) return;
            FirebaseMessaging.getInstance().getToken().addOnSuccessListener(token -> preferences(context).edit().putString("token", token).apply());
        } catch (RuntimeException ignored) { }
    }
    public static void requestPermission(Activity activity) {
        activity.runOnUiThread(() -> {
            channel(activity);
            preferences(activity).edit().putBoolean("asked", true).apply();
            if (Build.VERSION.SDK_INT >= 33 && activity.checkSelfPermission(Manifest.permission.POST_NOTIFICATIONS) != PackageManager.PERMISSION_GRANTED)
                activity.requestPermissions(new String[] { Manifest.permission.POST_NOTIFICATIONS }, 8719);
            refreshToken(activity);
        });
    }
    public static String state(Activity activity) {
        SharedPreferences prefs = preferences(activity);
        boolean allowed = allowed(activity);
        if (allowed && prefs.getBoolean("enabled", false) && prefs.getString("token", "").isEmpty()) refreshToken(activity);
        boolean open = false;
        Intent intent = activity.getIntent();
        if (intent != null && "challenges".equals(intent.getStringExtra("memotopia_route"))) {
            // Taps only open the currently authenticated inbox; they never act on a match or another account.
            open = prefs.getBoolean("enabled", false);
            intent.removeExtra("memotopia_route"); intent.removeExtra("memotopia_binding");
        }
        try {
            return new JSONObject().put("permission", allowed ? "allowed" : prefs.getBoolean("asked", false) ? "denied" : "unknown")
                .put("token", prefs.getString("token", "")).put("environment", "production").put("open", open).toString();
        } catch (Exception ignored) { return "{}"; }
    }
    public static void openSettings(Activity activity) {
        activity.runOnUiThread(() -> activity.startActivity(new Intent(Settings.ACTION_APPLICATION_DETAILS_SETTINGS, Uri.parse("package:" + activity.getPackageName()))));
    }
}
