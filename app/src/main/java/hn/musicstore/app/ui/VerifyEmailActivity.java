package hn.musicstore.app.ui;

import android.content.Intent;
import android.os.Bundle;
import android.view.View;

import androidx.appcompat.app.AppCompatActivity;
import androidx.lifecycle.ViewModelProvider;

import hn.musicstore.app.databinding.ActivityVerifyEmailBinding;
import hn.musicstore.app.util.Resource;
import hn.musicstore.app.util.Ui;
import hn.musicstore.app.viewmodel.AuthViewModel;

public class VerifyEmailActivity extends AppCompatActivity {
    public static final String EXTRA_EMAIL = "email";

    private ActivityVerifyEmailBinding b;
    private AuthViewModel vm;

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        b = ActivityVerifyEmailBinding.inflate(getLayoutInflater());
        setContentView(b.getRoot());
        vm = new ViewModelProvider(this).get(AuthViewModel.class);

        String email = getIntent().getStringExtra(EXTRA_EMAIL);
        if (email != null) b.etEmail.setText(email);

        b.btnBack.setOnClickListener(v -> finish());
        b.btnVerify.setOnClickListener(v -> verify());
        b.tvResend.setOnClickListener(v -> resend());
    }

    private void verify() {
        String email = Ui.text(b.etEmail);
        String codigo = Ui.text(b.etCodigo);
        if (email.isEmpty() || codigo.length() < 4) {
            Ui.toast(this, "Escribe tu correo y el código que te llegó");
            return;
        }

        b.progress.setVisibility(View.VISIBLE);
        vm.verifyEmail(email, codigo).observe(this, res -> {
            if (res.status == Resource.Status.LOADING) return;
            b.progress.setVisibility(View.GONE);

            if (res.status == Resource.Status.SUCCESS) {
                Ui.toast(this, res.data != null ? res.data.message : "Cuenta verificada");
                Intent i = new Intent(this, LoginActivity.class);
                i.addFlags(Intent.FLAG_ACTIVITY_CLEAR_TOP | Intent.FLAG_ACTIVITY_NEW_TASK);
                startActivity(i);
                finish();
            } else {
                Ui.toast(this, res.message);
            }
        });
    }

    private void resend() {
        String email = Ui.text(b.etEmail);
        if (email.isEmpty()) {
            Ui.toast(this, "Escribe tu correo");
            return;
        }
        vm.resendVerification(email).observe(this, res -> {
            if (res.status == Resource.Status.LOADING) return;
            Ui.toast(this, res.status == Resource.Status.SUCCESS && res.data != null ? res.data.message : res.message);
        });
    }
}
