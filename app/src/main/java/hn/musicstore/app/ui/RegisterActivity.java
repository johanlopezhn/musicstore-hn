package hn.musicstore.app.ui;

import android.content.Intent;
import android.os.Bundle;
import android.util.Patterns;
import android.view.View;

import androidx.appcompat.app.AppCompatActivity;
import androidx.lifecycle.ViewModelProvider;

import hn.musicstore.app.databinding.ActivityRegisterBinding;
import hn.musicstore.app.util.Resource;
import hn.musicstore.app.util.Ui;
import hn.musicstore.app.viewmodel.AuthViewModel;

public class RegisterActivity extends AppCompatActivity {
    private ActivityRegisterBinding b;
    private AuthViewModel vm;

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        b = ActivityRegisterBinding.inflate(getLayoutInflater());
        setContentView(b.getRoot());
        vm = new ViewModelProvider(this).get(AuthViewModel.class);

        b.btnBack.setOnClickListener(v -> finish());
        b.btnRegister.setOnClickListener(v -> register());
    }

    private void register() {
        String nombre = Ui.text(b.etNombre);
        String email = Ui.text(b.etEmail);
        String password = Ui.text(b.etPassword);

        if (nombre.length() < 2) {
            Ui.toast(this, "Escribe tu nombre");
            return;
        }
        if (!Patterns.EMAIL_ADDRESS.matcher(email).matches()) {
            Ui.toast(this, "El correo no es válido");
            return;
        }
        // Mismas reglas que la API: mínimo 8 caracteres con letras y números
        if (password.length() < 8 || !password.matches(".*[A-Za-z].*") || !password.matches(".*\\d.*")) {
            Ui.toast(this, "La contraseña debe tener mínimo 8 caracteres, con letras y números");
            return;
        }

        b.progress.setVisibility(View.VISIBLE);
        b.btnRegister.setEnabled(false);
        vm.register(nombre, email, password).observe(this, res -> {
            if (res.status == Resource.Status.LOADING) return;
            b.progress.setVisibility(View.GONE);
            b.btnRegister.setEnabled(true);

            if (res.status == Resource.Status.SUCCESS) {
                Ui.toast(this, res.data != null ? res.data.message : "Registro exitoso");
                Intent i = new Intent(this, VerifyEmailActivity.class);
                i.putExtra(VerifyEmailActivity.EXTRA_EMAIL, email);
                startActivity(i);
                finish();
            } else {
                Ui.toast(this, res.message);
            }
        });
    }
}
