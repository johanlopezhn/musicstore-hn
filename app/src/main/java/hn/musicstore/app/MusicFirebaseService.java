package hn.musicstore.app;

import android.annotation.SuppressLint;
import android.app.PendingIntent;
import android.content.Intent;

import androidx.annotation.NonNull;
import androidx.core.app.NotificationCompat;
import androidx.core.app.NotificationManagerCompat;

import com.google.firebase.messaging.FirebaseMessagingService;
import com.google.firebase.messaging.RemoteMessage;

import hn.musicstore.app.data.ServiceLocator;
import hn.musicstore.app.ui.MainActivity;

public class MusicFirebaseService extends FirebaseMessagingService {

    /** Firebase cambió el token del dispositivo: se lo avisamos a la API. */
    @Override
    public void onNewToken(@NonNull String token) {
        ServiceLocator.repository().updateFcmToken(token);
    }

    /** Mensaje recibido con la app abierta (en segundo plano Android muestra la notificación solo). */
    @SuppressLint("MissingPermission")
    @Override
    public void onMessageReceived(@NonNull RemoteMessage message) {
        RemoteMessage.Notification n = message.getNotification();
        if (n == null) return;

        Intent intent = new Intent(this, MainActivity.class);
        intent.addFlags(Intent.FLAG_ACTIVITY_CLEAR_TOP);
        PendingIntent pending = PendingIntent.getActivity(
                this, 0, intent, PendingIntent.FLAG_IMMUTABLE | PendingIntent.FLAG_UPDATE_CURRENT);

        NotificationCompat.Builder builder = new NotificationCompat.Builder(this, MusicStoreApp.CHANNEL_ID)
                .setSmallIcon(R.drawable.ic_notification)
                .setContentTitle(n.getTitle())
                .setContentText(n.getBody())
                .setAutoCancel(true)
                .setContentIntent(pending);

        NotificationManagerCompat manager = NotificationManagerCompat.from(this);
        if (manager.areNotificationsEnabled()) {
            try {
                manager.notify((int) System.currentTimeMillis(), builder.build());
            } catch (SecurityException ignored) {
                // el usuario no concedió el permiso de notificaciones
            }
        }
    }
}
