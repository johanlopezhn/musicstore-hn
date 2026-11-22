package hn.musicstore.app.util;

import com.google.gson.JsonElement;
import com.google.gson.JsonObject;
import com.google.gson.JsonParser;

import java.util.Map;

import retrofit2.Response;

/** Convierte el cuerpo de error de la API en un mensaje legible para el usuario. */
public final class ApiError {
    private ApiError() { }

    public static String parse(Response<?> response) {
        try {
            if (response.errorBody() != null) {
                String raw = response.errorBody().string();
                JsonElement root = JsonParser.parseString(raw);
                if (root.isJsonObject()) {
                    JsonObject obj = root.getAsJsonObject();
                    // { "success": false, "message": "..." }
                    if (obj.has("message") && !obj.get("message").isJsonNull()) {
                        return obj.get("message").getAsString();
                    }
                    // Errores de validación de ASP.NET: { "errors": { "Campo": ["mensaje"] } }
                    if (obj.has("errors") && obj.get("errors").isJsonObject()) {
                        for (Map.Entry<String, JsonElement> e : obj.getAsJsonObject("errors").entrySet()) {
                            if (e.getValue().isJsonArray() && e.getValue().getAsJsonArray().size() > 0) {
                                return e.getValue().getAsJsonArray().get(0).getAsString();
                            }
                        }
                    }
                }
            }
        } catch (Exception ignored) {
            // si no se puede leer, se usa el mensaje por código
        }
        switch (response.code()) {
            case 401: return "Tu sesión no es válida. Inicia sesión de nuevo";
            case 403: return "No tienes permiso para hacer esto";
            case 404: return "No se encontró lo que buscas";
            case 413: return "El archivo es demasiado grande";
            default: return "Ocurrió un error (" + response.code() + ")";
        }
    }
}
