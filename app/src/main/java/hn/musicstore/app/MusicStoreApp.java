package hn.musicstore.app;

import android.app.Application;
import android.app.NotificationChannel;
import android.app.NotificationManager;
import android.content.Intent;
import android.os.Build;
import android.os.Handler;
import android.os.Looper;
import android.widget.Toast;

import hn.musicstore.app.data.ServiceLocator;
import hn.musicstore.app.ui.LoginActivity;

public class MusicStoreApp extends Application {
    public static final String CHANNEL_ID = "grupos";

    @Override
    public void onCreate() {
        super.onCreate();
        ServiceLocator.init(this);
        createNotificationChannel();

        // Si el refresh token venció, se vuelve a la pantalla de login
        ServiceLocator.session().setOnSessionExpired(() ->
                new Handler(Looper.getMainLooper()).post(() -> {
                    Toast.makeText(this, R.string.session_expired, Toast.LENGTH_LONG).show();
                    Intent intent = new Intent(this, LoginActivity.class);
                    intent.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK | Intent.FLAG_ACTIVITY_CLEAR_TASK);
                    startActivity(intent);
                }));
    }

    private void createNotificationChannel() {
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.O) {
            NotificationChannel channel = new NotificationChannel(
                    CHANNEL_ID, getString(R.string.channel_name), NotificationManager.IMPORTANCE_DEFAULT);
            NotificationManager manager = getSystemService(NotificationManager.class);
            if (manager != null) manager.createNotificationChannel(channel);
        }
    }
}
