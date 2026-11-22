package hn.musicstore.app.viewmodel;

import android.app.Application;
import android.net.Uri;

import androidx.annotation.NonNull;
import androidx.lifecycle.AndroidViewModel;
import androidx.lifecycle.LiveData;

import hn.musicstore.app.data.Models;
import hn.musicstore.app.data.MusicRepository;
import hn.musicstore.app.data.ServiceLocator;
import hn.musicstore.app.util.Resource;

public class PerfilViewModel extends AndroidViewModel {
    private final MusicRepository repo = ServiceLocator.repository();

    public PerfilViewModel(@NonNull Application app) { super(app); }

    public LiveData<Resource<Models.UsuarioDto>> cargar() { return repo.getPerfil(); }

    public LiveData<Resource<Models.UsuarioDto>> guardar(String nombre, String descripcion, String carrera) {
        return repo.updatePerfil(nombre, descripcion, carrera);
    }

    public LiveData<Resource<Models.UsuarioDto>> cambiarFoto(Uri uri) {
        return repo.cambiarFoto(getApplication(), uri);
    }

    public void logout(Runnable done) { repo.logout(done); }
}
