package hn.musicstore.app.util;

import android.content.Context;
import android.widget.EditText;
import android.widget.Toast;

public final class Ui {
    private Ui() { }

    public static String text(EditText e) {
        return e.getText() == null ? "" : e.getText().toString().trim();
    }

    public static void toast(Context c, String message) {
        Toast.makeText(c, message, Toast.LENGTH_LONG).show();
    }

    /** "2026-11-15T18:30:00Z" -> "2026-11-15" */
    public static String date(String iso) {
        return iso != null && iso.length() >= 10 ? iso.substring(0, 10) : "";
    }
}
