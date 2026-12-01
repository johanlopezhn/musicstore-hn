package hn.musicstore.app.ui;

import android.Manifest;
import android.content.Intent;
import android.content.pm.PackageManager;
import android.os.Build;
import android.os.Bundle;
import android.view.View;

import androidx.activity.result.ActivityResultLauncher;
import androidx.activity.result.contract.ActivityResultContracts;
import androidx.appcompat.app.AppCompatActivity;
import androidx.core.content.ContextCompat;
import androidx.fragment.app.Fragment;
import androidx.lifecycle.ViewModelProvider;

import hn.musicstore.app.R;
import hn.musicstore.app.data.ServiceLocator;
import hn.musicstore.app.databinding.ActivityMainBinding;
import hn.musicstore.app.util.PushTokenHelper;
import hn.musicstore.app.util.Ui;
import hn.musicstore.app.viewmodel.FeedViewModel;

public class MainActivity extends AppCompatActivity {
    private ActivityMainBinding b;

    // Al volver de subir contenido se refresca el feed
    private final ActivityResultLauncher<Intent> uploadLauncher = registerForActivityResult(
            new ActivityResultContracts.StartActivityForResult(), result -> {
                if (result.getResultCode() == RESULT_OK) {
                    new ViewModelProvider(this).get(FeedViewModel.class).refresh();
                }
            });

    private final ActivityResultLauncher<String> notificationPermission = registerForActivityResult(
            new ActivityResultContracts.RequestPermission(), granted -> {
                if (!granted) Ui.toast(this, getString(R.string.notifications_denied));
            });

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);

        if (!ServiceLocator.session().isLoggedIn()) {
            startActivity(new Intent(this, LoginActivity.class));
            finish();
            return;
        }

        b = ActivityMainBinding.inflate(getLayoutInflater());
        setContentView(b.getRoot());

        if (savedInstanceState == null) show(new FeedFragment());

        b.bottomNav.setOnItemSelectedListener(item -> {
            int id = item.getItemId();
            Fragment f;
            if (id == R.id.nav_feed) f = new FeedFragment();
            else if (id == R.id.nav_groups) f = new GruposFragment();
            else f = new PerfilFragment();
            show(f);
            b.fabUpload.setVisibility(id == R.id.nav_profile ? View.GONE : View.VISIBLE);
            return true;
        });

        b.fabUpload.setOnClickListener(v -> uploadLauncher.launch(new Intent(this, UploadActivity.class)));

        b.getRoot().post(this::askNotificationPermission);
        // Mantiene actualizado en la API el token de notificaciones de este dispositivo
        PushTokenHelper.fetch(token -> ServiceLocator.repository().updateFcmToken(token));
    }

    private void show(Fragment fragment) {
        getSupportFragmentManager().beginTransaction()
                .replace(R.id.container, fragment)
                .commit();
    }

    private void askNotificationPermission() {
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.TIRAMISU
                && ContextCompat.checkSelfPermission(this, Manifest.permission.POST_NOTIFICATIONS)
                != PackageManager.PERMISSION_GRANTED) {
            notificationPermission.launch(Manifest.permission.POST_NOTIFICATIONS);
        }
    }
}
