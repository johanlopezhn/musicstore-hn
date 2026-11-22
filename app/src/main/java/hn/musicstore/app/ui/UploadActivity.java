package hn.musicstore.app.ui;

import android.Manifest;
import android.content.Intent;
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

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        b = ActivityUploadBinding.inflate(getLayoutInflater());
        setContentView(b.getRoot());
        vm = new ViewModelProvider(this).get(UploadViewModel.class);

        b.btnElegir.setOnClickListener(v ->
                pickFile.launch(new String[]{"audio/mpeg", "audio/mp3", "video/mp4"}));
        b.btnGrabar.setOnClickListener(v -> toggleRecording());
        b.btnSubir.setOnClickListener(v -> upload());

        b.rgVisibilidad.setOnCheckedChangeListener((group, id) -> {
            boolean shareWithGroup = id == R.id.rbGrupo;
            b.spGrupo.setVisibility(shareWithGroup ? View.VISIBLE : View.GONE);
            if (shareWithGroup && !gruposLoaded) loadGroups();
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

        setLoading(true);
        vm.subir(selectedUri, selectedName, selectedMime, selectedSize, titulo, visibilidad, grupoId)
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
