package hn.musicstore.app.viewmodel;

import android.app.Application;

import androidx.annotation.NonNull;
import androidx.lifecycle.AndroidViewModel;
import androidx.lifecycle.LiveData;

import hn.musicstore.app.data.Models;
import hn.musicstore.app.data.MusicRepository;
import hn.musicstore.app.data.ServiceLocator;
import hn.musicstore.app.util.Resource;

public class AuthViewModel extends AndroidViewModel {
    private final MusicRepository repo = ServiceLocator.repository();

    public AuthViewModel(@NonNull Application app) { super(app); }

    public LiveData<Resource<Models.AuthResponse>> login(String email, String password) {
        return repo.login(email, password);
    }

    public LiveData<Resource<Models.MessageResponse>> register(String nombre, String email, String password) {
        return repo.register(nombre, email, password);
    }

    public LiveData<Resource<Models.MessageResponse>> verifyEmail(String email, String codigo) {
        return repo.verifyEmail(email, codigo);
    }

    public LiveData<Resource<Models.MessageResponse>> resendVerification(String email) {
        return repo.resendVerification(email);
    }

    public LiveData<Resource<Models.MessageResponse>> forgotPassword(String email) {
        return repo.forgotPassword(email);
    }

    public LiveData<Resource<Models.MessageResponse>> resetPassword(String email, String codigo, String nueva) {
        return repo.resetPassword(email, codigo, nueva);
    }
}
