package hn.musicstore.app.ui;

import android.os.Bundle;
import android.view.View;

import androidx.appcompat.app.AppCompatActivity;
import androidx.media3.common.MediaItem;
import androidx.media3.common.PlaybackException;
import androidx.media3.common.Player;
import androidx.media3.common.util.UnstableApi;
import androidx.media3.datasource.HttpDataSource;
import androidx.media3.datasource.okhttp.OkHttpDataSource;
import androidx.media3.exoplayer.ExoPlayer;
import androidx.media3.exoplayer.source.DefaultMediaSourceFactory;

import hn.musicstore.app.BuildConfig;
import hn.musicstore.app.data.ServiceLocator;
import hn.musicstore.app.databinding.ActivityPlayerBinding;

/**
 * Reproduce el audio/video con streaming desde /api/multimedia/{id}/stream.
 * Usa el mismo OkHttp de la app: agrega el token y lo renueva si vence. Soporta adelantar y retroceder.
 */
@androidx.annotation.OptIn(markerClass = UnstableApi.class)
public class PlayerActivity extends AppCompatActivity {
    public static final String EXTRA_ID = "id";
    public static final String EXTRA_TITULO = "titulo";
    public static final String EXTRA_AUTOR = "autor";
    public static final String EXTRA_TIPO = "tipo";

    private ActivityPlayerBinding b;
    private ExoPlayer player;
    private long playbackPosition;
    private boolean playWhenReady = true;
    private boolean stopped;

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        b = ActivityPlayerBinding.inflate(getLayoutInflater());
        setContentView(b.getRoot());

        b.tvTitulo.setText(getIntent().getStringExtra(EXTRA_TITULO));
        b.tvAutor.setText(getIntent().getStringExtra(EXTRA_AUTOR));
        b.btnBack.setOnClickListener(v -> finish());
        b.btnStop.setOnClickListener(v -> detener());
    }

    @Override
    protected void onStart() {
        super.onStart();
        startPlayer();
    }

    @Override
    protected void onStop() {
        super.onStop();
        if (player != null) {
            playbackPosition = stopped ? 0 : player.getCurrentPosition();
            playWhenReady = !stopped && player.getPlayWhenReady();
        }
        releasePlayer();   // se libera para no seguir consumiendo datos en segundo plano
    }

    private void startPlayer() {
        int id = getIntent().getIntExtra(EXTRA_ID, -1);
        if (id < 0) {
            finish();
            return;
        }
        b.tvError.setVisibility(View.GONE);

        OkHttpDataSource.Factory dataSource = new OkHttpDataSource.Factory(ServiceLocator.okHttp());
        player = new ExoPlayer.Builder(this)
                .setMediaSourceFactory(new DefaultMediaSourceFactory(dataSource))
                .build();
        b.playerView.setPlayer(player);

        MediaItem item = new MediaItem.Builder()
                .setUri(BuildConfig.BASE_URL + "api/multimedia/" + id + "/stream")
                .build();

        player.addListener(new Player.Listener() {
            @Override
            public void onPlayerError(PlaybackException error) {
                String msg = "No se pudo reproducir este contenido";
                if (error.getCause() instanceof HttpDataSource.InvalidResponseCodeException) {
                    int code = ((HttpDataSource.InvalidResponseCodeException) error.getCause()).responseCode;
                    if (code == 403) msg = "No tienes permiso para escuchar este contenido";
                    else if (code == 404) msg = "El archivo ya no existe";
                }
                b.tvError.setText(msg);
                b.tvError.setVisibility(View.VISIBLE);
            }
        });

        player.setMediaItem(item);
        player.prepare();
        player.seekTo(playbackPosition);
        player.setPlayWhenReady(playWhenReady);
    }

    private void detener() {
        if (player == null) return;
        stopped = true;
        player.stop();
        player.setPlayWhenReady(false);
    }

    private void releasePlayer() {
        if (player != null) {
            player.release();
            player = null;
        }
        b.playerView.setPlayer(null);
    }
}
