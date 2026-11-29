package com.memotopia.push;

import android.app.Notification;
import android.app.NotificationManager;
import android.app.PendingIntent;
import android.content.Context;
import android.content.Intent;
import android.content.SharedPreferences;
import com.google.firebase.messaging.FirebaseMessagingService;
import com.google.firebase.messaging.RemoteMessage;
import java.util.Map;

public final class PushMessagingService extends FirebaseMessagingService {
    @Override public void onNewToken(String token) { PushBridge.preferences(this).edit().putString("token", token).apply(); }
    @Override public void onMessageReceived(RemoteMessage message) {
        SharedPreferences prefs = PushBridge.preferences(this);
        Map<String, String> data = message.getData();
        if (!prefs.getBoolean("enabled", false) || PushBridge.foreground || !PushBridge.allowed(this)
            || !"challenges".equals(data.get("route")) || !String.valueOf(prefs.getLong("binding",0)).equals(data.get("binding"))) return;
        String event = data.get("event");
        if (event == null || !event.matches("[0-9]{1,20}")) return;
        // One stable notification per outbox event. A retry replaces it instead of duplicating it.
        Intent launch = getPackageManager().getLaunchIntentForPackage(getPackageName());
        if (launch == null) return;
        launch.addFlags(Intent.FLAG_ACTIVITY_SINGLE_TOP | Intent.FLAG_ACTIVITY_CLEAR_TOP);
        launch.putExtra("memotopia_route", "challenges"); launch.putExtra("memotopia_binding", data.get("binding"));
        int id = event.hashCode();
        PendingIntent intent = PendingIntent.getActivity(this,id,launch,PendingIntent.FLAG_UPDATE_CURRENT | PendingIntent.FLAG_IMMUTABLE);
        PushBridge.channel(this);
        Notification.Builder builder = android.os.Build.VERSION.SDK_INT >= 26 ? new Notification.Builder(this,PushBridge.CHANNEL) : new Notification.Builder(this);
        int icon = getResources().getIdentifier("memotopia_notification", "drawable", getPackageName());
        if (icon == 0) icon = android.R.drawable.ic_dialog_info;
        builder.setSmallIcon(icon).setContentTitle("Memotopia").setContentText(data.get("body"))
            .setContentIntent(intent).setAutoCancel(true).setOnlyAlertOnce(true).setCategory(Notification.CATEGORY_SOCIAL);
        try { ((NotificationManager)getSystemService(Context.NOTIFICATION_SERVICE)).notify(id,builder.build()); }
        catch (SecurityException ignored) { }
    }
}
