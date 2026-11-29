package hn.musicstore.app.ui;

import android.Manifest;
import android.content.Intent;
import android.content.pm.PackageManager;
import android.graphics.Bitmap;
import android.location.Location;
import android.location.LocationManager;
import android.media.MediaMetadataRetriever;
import android.media.MediaRecorder;
import android.net.Uri;
import android.provider.Settings;
import android.os.Build;
import android.os.Bundle;
import android.view.View;
import android.widget.ArrayAdapter;

import androidx.activity.result.ActivityResultLauncher;
import androidx.activity.result.contract.ActivityResultContracts;
import androidx.appcompat.app.AppCompatActivity;
import androidx.lifecycle.ViewModelProvider;

import java.io.File;
import java.io.FileOutputStream;
import java.io.IOException;
import java.util.ArrayList;
import java.util.List;
import java.util.Locale;

import hn.musicstore.app.R;
import hn.musicstore.app.data.Models;
import hn.musicstore.app.databinding.ActivityUploadBinding;
import hn.musicstore.app.util.FileUtil;
import hn.musicstore.app.util.Resource;
import hn.musicstore.app.util.Ui;
import hn.musicstore.app.viewmodel.UploadViewModel;

/** Sube un MP3/MP4 elegido del teléfono, o un audio grabado con el micrófono. */
public class UploadActivity extends AppCompatActivity {
    private ActivityUploadBinding b;
    private UploadViewModel vm;

    private Uri selectedUri;
    private String selectedName;
    private String selectedMime;
    private long selectedSize;

    private final List<Models.GrupoDto> grupos = new ArrayList<>();
    private boolean gruposLoaded;

    private MediaRecorder recorder;
    private File recordingFile;
    private boolean recording;
    private boolean micRequested;

    private Uri thumbnailUri;
    private Double latitud;
    private Double longitud;
    private boolean usarUbicacion;

    private final ActivityResultLauncher<String[]> pickFile = registerForActivityResult(
            new ActivityResultContracts.OpenDocument(), uri -> {
                if (uri != null) setSelected(uri);
            });

    private final ActivityResultLauncher<String> micPermission = registerForActivityResult(
            new ActivityResultContracts.RequestPermission(), granted -> {
                if (granted) startRecording();
                else if (!shouldShowRequestPermissionRationale(Manifest.permission.RECORD_AUDIO)) {
                    Ui.toast(this, getString(R.string.mic_denied));
                    openAppSettings();
                } else {
                    Ui.toast(this, "Sin permiso del micrófono no se puede grabar");
                }
            });

    private final ActivityResultLauncher<String> locationPermission = registerForActivityResult(
            new ActivityResultContracts.RequestPermission(), granted -> {
                if (granted) {
                    leerUbicacion();
                } else {
                    Ui.toast(this, getString(R.string.location_denied));
                    usarUbicacion = false;
                    b.cbUbicacion.setChecked(false);
                }
            });

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        b = ActivityUploadBinding.inflate(getLayoutInflater());
        setContentView(b.getRoot());
        vm = new ViewModelProvider(this).get(UploadViewModel.class);

        b.btnBack.setOnClickListener(v -> finish());
        b.btnElegir.setOnClickListener(v ->
                pickFile.launch(new String[]{"audio/mpeg", "audio/mp3", "video/mp4"}));
        b.btnGrabar.setOnClickListener(v -> toggleRecording());
        b.btnSubir.setOnClickListener(v -> upload());

        b.rgVisibilidad.setOnCheckedChangeListener((group, id) -> {
            boolean shareWithGroup = id == R.id.rbGrupo;
            b.spGrupo.setVisibility(shareWithGroup ? View.VISIBLE : View.GONE);
            if (shareWithGroup && !gruposLoaded) loadGroups();
        });

        b.cbUbicacion.setOnCheckedChangeListener((button, checked) -> {
            usarUbicacion = checked;
            if (!checked) {
                latitud = null;
                longitud = null;
                return;
            }
            if (checkSelfPermission(Manifest.permission.ACCESS_FINE_LOCATION)
                    == PackageManager.PERMISSION_GRANTED) {
                leerUbicacion();
            } else {
                locationPermission.launch(Manifest.permission.ACCESS_FINE_LOCATION);
            }
        });
    }

    private void loadGroups() {
        vm.grupos().observe(this, res -> {
            if (res.status == Resource.Status.LOADING) return;
            if (res.status == Resource.Status.SUCCESS && res.data != null) {
                gruposLoaded = true;
                grupos.clear();
                grupos.addAll(res.data);
                List<String> names = new ArrayList<>();
                for (Models.GrupoDto g : grupos) names.add(g.nombre);
                if (names.isEmpty()) {
                    Ui.toast(this, "Todavía no perteneces a ningún grupo. Crea uno en la pestaña Grupos");
                }
                b.spGrupo.setAdapter(new ArrayAdapter<>(this, android.R.layout.simple_spinner_dropdown_item, names));
            } else {
                Ui.toast(this, res.message);
            }
        });
    }

    private void setSelected(Uri uri) {
        FileUtil.FileInfo info = FileUtil.resolve(getContentResolver(), uri);
        String name = FileUtil.ensureAllowedName(info);
        if (name == null) {
            Ui.toast(this, "Solo se permiten archivos MP3 o MP4");
            return;
        }
        selectedUri = uri;
        selectedName = name;
        selectedSize = info.size;
        selectedMime = name.toLowerCase(Locale.ROOT).endsWith(".mp3") ? "audio/mpeg" : "video/mp4";

        String size = info.size > 0 ? String.format(Locale.US, " (%.1f MB)", info.size / 1048576.0) : "";
        b.tvArchivo.setText(name + size);

        thumbnailUri = null;
        if ("video/mp4".equals(selectedMime)) {
            thumbnailUri = generarMiniatura(uri);
        }
    }

    private Uri generarMiniatura(Uri uri) {
        MediaMetadataRetriever retriever = new MediaMetadataRetriever();
        try {
            retriever.setDataSource(this, uri);
            Bitmap bitmap = retriever.getFrameAtTime(0, MediaMetadataRetriever.OPTION_CLOSEST_SYNC);
            if (bitmap == null) return null;
            bitmap = escalar(bitmap, 480);
            File archivo = new File(getCacheDir(), "miniature_" + System.currentTimeMillis() + ".jpg");
            try (FileOutputStream out = new FileOutputStream(archivo)) {
                bitmap.compress(Bitmap.CompressFormat.JPEG, 80, out);
            }
            return Uri.fromFile(archivo);
        } catch (Exception e) {
            return null;
        } finally {
            try {
                retriever.release();
            } catch (IOException ignored) {
            }
        }
    }

    private Bitmap escalar(Bitmap bitmap, int max) {
        float ratio = Math.min(1f, (float) max / Math.max(bitmap.getWidth(), bitmap.getHeight()));
        if (ratio >= 1f) return bitmap;
        Bitmap result = Bitmap.createScaledBitmap(bitmap,
                Math.round(bitmap.getWidth() * ratio), Math.round(bitmap.getHeight() * ratio), true);
        bitmap.recycle();
        return result;
    }

    private void leerUbicacion() {
        if (checkSelfPermission(Manifest.permission.ACCESS_FINE_LOCATION)
                != PackageManager.PERMISSION_GRANTED) return;
        LocationManager manager = (LocationManager) getSystemService(LOCATION_SERVICE);
        Location location = null;
        try {
            if (manager != null) {
                location = manager.getLastKnownLocation(LocationManager.NETWORK_PROVIDER);
                if (location == null) location = manager.getLastKnownLocation(LocationManager.GPS_PROVIDER);
            }
        } catch (SecurityException ignored) {
            location = null;
        }
        if (location == null) {
            Ui.toast(this, getString(R.string.location_unavailable));
            usarUbicacion = false;
            latitud = null;
            longitud = null;
            b.cbUbicacion.setChecked(false);
            return;
        }
        latitud = location.getLatitude();
        longitud = location.getLongitude();
    }

    // ---------- Grabación ----------
    private void toggleRecording() {
        if (recording) {
            stopRecording();
        } else if (checkSelfPermission(Manifest.permission.RECORD_AUDIO)
                == android.content.pm.PackageManager.PERMISSION_GRANTED) {
            startRecording();
        } else if (micRequested && !shouldShowRequestPermissionRationale(Manifest.permission.RECORD_AUDIO)) {
            Ui.toast(this, getString(R.string.mic_denied));
            openAppSettings();
        } else {
            micRequested = true;
            micPermission.launch(Manifest.permission.RECORD_AUDIO);
        }
    }

    private void openAppSettings() {
        Intent i = new Intent(Settings.ACTION_APPLICATION_DETAILS_SETTINGS);
        i.setData(Uri.fromParts("package", getPackageName(), null));
        startActivity(i);
    }

    @SuppressWarnings("deprecation")
    private void startRecording() {
        try {
            recordingFile = new File(getCacheDir(), "grabacion_" + System.currentTimeMillis() + ".mp4");
            recorder = Build.VERSION.SDK_INT >= Build.VERSION_CODES.S ? new MediaRecorder(this) : new MediaRecorder();
            recorder.setAudioSource(MediaRecorder.AudioSource.MIC);
            recorder.setOutputFormat(MediaRecorder.OutputFormat.MPEG_4);
            recorder.setAudioEncoder(MediaRecorder.AudioEncoder.AAC);
            recorder.setAudioEncodingBitRate(128000);
            recorder.setAudioSamplingRate(44100);
            recorder.setOutputFile(recordingFile.getAbsolutePath());
            recorder.prepare();
            recorder.start();
            recording = true;
            b.btnGrabar.setText(R.string.stop_recording);
        } catch (IOException | RuntimeException e) {
            releaseRecorder();
            Ui.toast(this, "No se pudo iniciar la grabación");
        }
    }

    private void stopRecording() {
        boolean ok = true;
        try {
            recorder.stop();
        } catch (RuntimeException e) {
            ok = false;   // grabación demasiado corta
        }
        releaseRecorder();

        if (ok && recordingFile != null) {
            setSelected(Uri.fromFile(recordingFile));
        } else {
            Ui.toast(this, "La grabación fue muy corta");
        }
    }

    private void releaseRecorder() {
        if (recorder != null) {
            recorder.release();
            recorder = null;
        }
        recording = false;
        b.btnGrabar.setText(R.string.record_audio);
    }

    // ---------- Subida ----------
    private void upload() {
        String titulo = Ui.text(b.etTitulo);
        if (titulo.isEmpty()) {
            Ui.toast(this, "Escribe un título");
            return;
        }
        if (selectedUri == null) {
            Ui.toast(this, "Elige un archivo o graba un audio");
            return;
        }

        String visibilidad = "Privado";
        Integer grupoId = null;
        if (b.rbGrupo.isChecked()) {
            int pos = b.spGrupo.getSelectedItemPosition();
            if (pos < 0 || pos >= grupos.size()) {
                Ui.toast(this, "Elige el grupo con el que compartes el contenido");
                return;
            }
            visibilidad = "Grupo";
            grupoId = grupos.get(pos).id;
        }

        if (usarUbicacion && latitud == null) {
            Ui.toast(this, getString(R.string.location_unavailable));
            return;
        }

        String genero = b.etGenero.getText().toString().trim();
        String etiquetas = b.etEtiquetas.getText().toString().trim();
        setLoading(true);
        vm.subir(selectedUri, selectedName, selectedMime, selectedSize, titulo, visibilidad, grupoId,
                genero, etiquetas, thumbnailUri,
                usarUbicacion ? latitud : null, usarUbicacion ? longitud : null)
                .observe(this, res -> {
                    if (res.status == Resource.Status.LOADING) return;
                    setLoading(false);
                    if (res.status == Resource.Status.SUCCESS) {
                        Ui.toast(this, "Contenido subido");
                        setResult(RESULT_OK);
                        finish();
                    } else {
                        Ui.toast(this, res.message);
                    }
                });
    }

    private void setLoading(boolean loading) {
        b.progress.setVisibility(loading ? View.VISIBLE : View.GONE);
        b.btnSubir.setEnabled(!loading);
    }

    @Override
    protected void onStop() {
        super.onStop();
        if (recording) {
            // Si la pantalla se oculta grabando, se descarta la grabación para no dejar el micrófono abierto
            try {
                recorder.stop();
            } catch (RuntimeException ignored) {
                // nada que guardar
            }
            releaseRecorder();
        }
    }
}
