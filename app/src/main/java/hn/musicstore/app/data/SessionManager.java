package hn.musicstore.app.data;

import android.content.Context;
import android.content.SharedPreferences;

import androidx.security.crypto.EncryptedSharedPreferences;
import androidx.security.crypto.MasterKey;

import java.io.IOException;
import java.security.GeneralSecurityException;

/** Guarda la sesión (tokens y datos básicos) cifrada con EncryptedSharedPreferences. */
public class SessionManager {
    public enum ExpireReason { EXPIRED, NETWORK }

    public interface SessionExpiredListener {
        void onExpired(ExpireReason reason);
    }

    private static final String K_ACCESS = "access";
    private static final String K_REFRESH = "refresh";
    private static final String K_ID = "user_id";
    private static final String K_NAME = "user_name";
    private static final String K_ROLE = "user_role";

    private final SharedPreferences prefs;
    private volatile SessionExpiredListener onSessionExpired;
    private boolean sessionExpiredNotified;

    public SessionManager(Context context) {
        try {
            MasterKey key = new MasterKey.Builder(context)
                    .setKeyScheme(MasterKey.KeyScheme.AES256_GCM)
                    .build();
            prefs = EncryptedSharedPreferences.create(
                    context, "session", key,
                    EncryptedSharedPreferences.PrefKeyEncryptionScheme.AES256_SIV,
                    EncryptedSharedPreferences.PrefValueEncryptionScheme.AES256_GCM);
        } catch (GeneralSecurityException | IOException e) {
            throw new IllegalStateException("No se pudo abrir el almacenamiento seguro", e);
        }
    }

    public synchronized void saveAuth(Models.AuthResponse auth) {
        sessionExpiredNotified = false;
        SharedPreferences.Editor ed = prefs.edit()
                .putString(K_ACCESS, auth.accessToken)
                .putString(K_REFRESH, auth.refreshToken);
        if (auth.usuario != null) {
            ed.putInt(K_ID, auth.usuario.id)
              .putString(K_NAME, auth.usuario.nombre)
              .putString(K_ROLE, auth.usuario.rol);
        }
        ed.apply();
    }

    public void saveName(String nombre) {
        prefs.edit().putString(K_NAME, nombre).apply();
    }

    public String getAccessToken() { return prefs.getString(K_ACCESS, null); }

    public String getRefreshToken() { return prefs.getString(K_REFRESH, null); }

    public int getUserId() { return prefs.getInt(K_ID, -1); }

    public String getUserName() { return prefs.getString(K_NAME, ""); }

    public boolean isAdmin() { return "Administrador".equals(prefs.getString(K_ROLE, null)); }

    public boolean isLoggedIn() { return getRefreshToken() != null; }

    public synchronized void clear() {
        prefs.edit().clear().apply();
    }

    public void setOnSessionExpired(SessionExpiredListener listener) {
        this.onSessionExpired = listener;
    }

    /** Se llama cuando el refresh token ya no sirve: la app vuelve a la pantalla de login. */
    public void notifyExpired() {
        notifyExpired(ExpireReason.EXPIRED);
    }

    public synchronized void notifyExpired(ExpireReason reason) {
        if (sessionExpiredNotified) return;
        sessionExpiredNotified = true;
        clear();
        SessionExpiredListener r = onSessionExpired;
        if (r != null) r.onExpired(reason);
    }
}
