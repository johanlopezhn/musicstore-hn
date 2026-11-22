package hn.musicstore.app.util;

import android.content.ContentResolver;
import android.database.Cursor;
import android.net.Uri;
import android.provider.OpenableColumns;

import java.io.File;
import java.util.Locale;

/** Datos de un archivo elegido por el usuario o grabado por la app. */
public final class FileUtil {
    private FileUtil() { }

    public static class FileInfo {
        public String name = "archivo";
        public long size = -1;
        public String mime;
    }

    public static FileInfo resolve(ContentResolver cr, Uri uri) {
        FileInfo info = new FileInfo();
        info.mime = cr.getType(uri);

        if ("file".equals(uri.getScheme()) && uri.getPath() != null) {
            File f = new File(uri.getPath());
            info.name = f.getName();
            info.size = f.length();
            return info;
        }

        try (Cursor c = cr.query(uri, null, null, null, null)) {
            if (c != null && c.moveToFirst()) {
                int n = c.getColumnIndex(OpenableColumns.DISPLAY_NAME);
                int s = c.getColumnIndex(OpenableColumns.SIZE);
                if (n >= 0 && !c.isNull(n)) info.name = c.getString(n);
                if (s >= 0 && !c.isNull(s)) info.size = c.getLong(s);
            }
        }
        return info;
    }

    /** Devuelve el nombre con extensión .mp3 o .mp4, o null si el archivo no es de esos tipos. */
    public static String ensureAllowedName(FileInfo info) {
        String lower = info.name.toLowerCase(Locale.ROOT);
        if (lower.endsWith(".mp3") || lower.endsWith(".mp4")) return info.name;

        String mime = info.mime == null ? "" : info.mime.toLowerCase(Locale.ROOT);
        if (mime.contains("mpeg") || mime.contains("mp3")) return info.name + ".mp3";
        if (mime.contains("mp4")) return info.name + ".mp4";
        return null;
    }
}
