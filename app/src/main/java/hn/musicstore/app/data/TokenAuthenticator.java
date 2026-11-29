package hn.musicstore.app.data;

import androidx.annotation.Nullable;

import java.io.IOException;

import okhttp3.Authenticator;
import okhttp3.Request;
import okhttp3.Response;
import okhttp3.Route;

/**
 * Se ejecuta cuando la API responde 401: renueva el access token con el refresh token y repite la petición.
 * Solo un hilo renueva a la vez; si el refresh falla, se cierra la sesión.
 */
public class TokenAuthenticator implements Authenticator {
    private final SessionManager session;
    private final ApiService refreshApi;   // cliente SIN interceptores, para no caer en un ciclo

    public TokenAuthenticator(SessionManager session, ApiService refreshApi) {
        this.session = session;
        this.refreshApi = refreshApi;
    }

    @Nullable
    @Override
    public synchronized Request authenticate(@Nullable Route route, Response response) throws IOException {
        // Un 401 en login/refresh significa credenciales malas: no se reintenta
        if (response.request().url().encodedPath().contains("/api/auth/")) return null;
        if (responseCount(response) >= 2) return null;

        String sent = response.request().header("Authorization");
        String current = session.getAccessToken();

        // Otro hilo ya renovó el token mientras esperábamos: solo repetimos con el nuevo
        if (current != null && sent != null && !sent.equals("Bearer " + current)) {
            return response.request().newBuilder().header("Authorization", "Bearer " + current).build();
        }

        String refresh = session.getRefreshToken();
        if (refresh == null) return null;

        retrofit2.Response<Models.AuthResponse> r;
        try {
            r = refreshApi.refresh(new Models.RefreshRequest(refresh)).execute();
        } catch (IOException e) {
            session.notifyExpired(SessionManager.ExpireReason.NETWORK);
            return null;
        }

        if (r.isSuccessful() && r.body() != null) {
            session.saveAuth(r.body());
            return response.request().newBuilder()
                    .header("Authorization", "Bearer " + r.body().accessToken)
                    .build();
        }
        if (r.code() == 401 || r.code() == 403) {
            session.notifyExpired(SessionManager.ExpireReason.EXPIRED);   // venció o fue revocado
        }
        return null;
    }

    private static int responseCount(Response response) {
        int count = 1;
        while ((response = response.priorResponse()) != null) count++;
        return count;
    }
}
