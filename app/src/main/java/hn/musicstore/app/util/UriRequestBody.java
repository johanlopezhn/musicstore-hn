package hn.musicstore.app.util;

import android.content.ContentResolver;
import android.net.Uri;

import androidx.annotation.Nullable;

import java.io.IOException;
import java.io.InputStream;

import okhttp3.MediaType;
import okhttp3.RequestBody;
import okio.BufferedSink;
import okio.Okio;

/** Envía un archivo leyéndolo por partes desde su Uri, sin cargarlo completo en memoria. */
public class UriRequestBody extends RequestBody {
    private final ContentResolver resolver;
    private final Uri uri;
    private final MediaType type;
    private final long length;

    public UriRequestBody(ContentResolver resolver, Uri uri, String mime, long length) {
        this.resolver = resolver;
        this.uri = uri;
        this.type = MediaType.parse(mime);
        this.length = length;
    }

    @Nullable
    @Override
    public MediaType contentType() { return type; }

    @Override
    public long contentLength() { return length > 0 ? length : -1; }

    @Override
    public void writeTo(BufferedSink sink) throws IOException {
        try (InputStream in = resolver.openInputStream(uri)) {
            if (in == null) throw new IOException("No se pudo abrir el archivo");
            sink.writeAll(Okio.source(in));
        }
    }
}
