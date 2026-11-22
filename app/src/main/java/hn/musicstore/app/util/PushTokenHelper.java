package hn.musicstore.app.util;

import com.google.firebase.messaging.FirebaseMessaging;

import java.util.function.Consumer;

/** Obtiene el token FCM del dispositivo. Si Firebase no está configurado, entrega null. */
public final class PushTokenHelper {
    private PushTokenHelper() { }

    public static void fetch(Consumer<String> callback) {
        try {
            FirebaseMessaging.getInstance().getToken()
                    .addOnCompleteListener(task ->
                            callback.accept(task.isSuccessful() ? task.getResult() : null));
        } catch (Exception e) {
            // Sin google-services.json Firebase no se inicializa y getInstance() lanza excepción
            callback.accept(null);
        }
    }
}
