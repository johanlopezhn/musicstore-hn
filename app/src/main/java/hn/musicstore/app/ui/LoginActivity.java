package hn.musicstore.app.ui;

import android.content.Intent;
import android.os.Bundle;
import android.util.Patterns;
import android.view.View;

import androidx.appcompat.app.AppCompatActivity;
import androidx.lifecycle.ViewModelProvider;

import hn.musicstore.app.R;
import hn.musicstore.app.data.ServiceLocator;
import hn.musicstore.app.databinding.ActivityLoginBinding;
import hn.musicstore.app.util.Resource;
import hn.musicstore.app.util.Ui;
import hn.musicstore.app.viewmodel.AuthViewModel;

public class LoginActivity extends AppCompatActivity {
    private ActivityLoginBinding b;
    private AuthViewModel vm;

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);

        b = ActivityLoginBinding.inflate(getLayoutInflater());
        setContentView(b.getRoot());

        // Si ya hay sesión guardada, se entra directo después de dibujar la pantalla
        if (ServiceLocator.session().isLoggedIn()) {
            b.getRoot().post(this::goMain);
            return;
        }

        vm = new ViewModelProvider(this).get(AuthViewModel.class);

        b.btnLogin.setOnClickListener(v -> login());
        b.tvRegister.setOnClickListener(v -> startActivity(new Intent(this, RegisterActivity.class)));
        b.tvForgot.setOnClickListener(v -> startActivity(new Intent(this, ForgotPasswordActivity.class)));
    }

    private void login() {
        b.tilEmail.setError(null);
        b.tilPassword.setError(null);

        String email = Ui.text(b.etEmail);
        String password = Ui.text(b.etPassword);
        if (email.isEmpty()) {
            b.tilEmail.setError(getString(R.string.email));
            b.tilEmail.requestFocus();
            return;
        }
        if (!Patterns.EMAIL_ADDRESS.matcher(email).matches()) {
            b.tilEmail.setError(getString(R.string.invalid_email));
            b.tilEmail.requestFocus();
            return;
        }
        if (password.isEmpty()) {
            b.tilPassword.setError(getString(R.string.password));
            b.tilPassword.requestFocus();
            return;
        }

        setLoading(true);
        vm.login(email, password).observe(this, res -> {
            if (res.status == Resource.Status.LOADING) return;
            setLoading(false);

            if (res.status == Resource.Status.SUCCESS) {
                goMain();
            } else if (res.code == 403) {
                // Cuenta sin verificar: se lleva al usuario a ingresar su código
                Ui.toast(this, res.message);
                Intent i = new Intent(this, VerifyEmailActivity.class);
                i.putExtra(VerifyEmailActivity.EXTRA_EMAIL, email);
                startActivity(i);
            } else {
                Ui.toast(this, res.message);
            }
        });
    }

    private void setLoading(boolean loading) {
        b.progress.setVisibility(loading ? View.VISIBLE : View.GONE);
        b.btnLogin.setEnabled(!loading);
    }

    private void goMain() {
        startActivity(new Intent(this, MainActivity.class));
        finish();
    }
}
