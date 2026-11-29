package hn.musicstore.app.ui;

import android.os.Bundle;
import android.view.View;

import androidx.appcompat.app.AppCompatActivity;
import androidx.lifecycle.ViewModelProvider;

import hn.musicstore.app.databinding.ActivityForgotPasswordBinding;
import hn.musicstore.app.util.Resource;
import hn.musicstore.app.util.Ui;
import hn.musicstore.app.viewmodel.AuthViewModel;

public class ForgotPasswordActivity extends AppCompatActivity {
    private ActivityForgotPasswordBinding b;
    private AuthViewModel vm;

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        b = ActivityForgotPasswordBinding.inflate(getLayoutInflater());
        setContentView(b.getRoot());
        vm = new ViewModelProvider(this).get(AuthViewModel.class);

        b.btnBack.setOnClickListener(v -> finish());
        b.btnSendCode.setOnClickListener(v -> sendCode());
        b.btnReset.setOnClickListener(v -> reset());
    }

    private void sendCode() {
        String email = Ui.text(b.etEmail);
        if (email.isEmpty()) {
            Ui.toast(this, "Escribe tu correo");
            return;
        }
        b.progress.setVisibility(View.VISIBLE);
        vm.forgotPassword(email).observe(this, res -> {
            if (res.status == Resource.Status.LOADING) return;
            b.progress.setVisibility(View.GONE);
            Ui.toast(this, res.status == Resource.Status.SUCCESS && res.data != null ? res.data.message : res.message);
        });
    }

    private void reset() {
        String email = Ui.text(b.etEmail);
        String codigo = Ui.text(b.etCodigo);
        String nueva = Ui.text(b.etNuevaPassword);
        if (email.isEmpty() || codigo.length() < 4) {
            Ui.toast(this, "Escribe tu correo y el código que te llegó");
            return;
        }
        if (nueva.length() < 8 || !nueva.matches(".*[A-Za-z].*") || !nueva.matches(".*\\d.*")) {
            Ui.toast(this, "La contraseña debe tener mínimo 8 caracteres, con letras y números");
            return;
        }

        b.progress.setVisibility(View.VISIBLE);
        vm.resetPassword(email, codigo, nueva).observe(this, res -> {
            if (res.status == Resource.Status.LOADING) return;
            b.progress.setVisibility(View.GONE);

            if (res.status == Resource.Status.SUCCESS) {
                Ui.toast(this, res.data != null ? res.data.message : "Contraseña actualizada");
                finish();
            } else {
                Ui.toast(this, res.message);
            }
        });
    }
}
