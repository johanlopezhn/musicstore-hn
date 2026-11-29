package hn.musicstore.app.viewmodel;

import android.app.Application;

import androidx.annotation.NonNull;
import androidx.lifecycle.AndroidViewModel;
import androidx.lifecycle.LiveData;
import androidx.lifecycle.MutableLiveData;
import androidx.lifecycle.Observer;

import java.util.List;

import hn.musicstore.app.data.Models;
import hn.musicstore.app.data.MusicRepository;
import hn.musicstore.app.data.ServiceLocator;
import hn.musicstore.app.util.Resource;

public class GruposViewModel extends AndroidViewModel {
    private final MusicRepository repo = ServiceLocator.repository();
    private final MutableLiveData<Resource<List<Models.GrupoDto>>> grupos = new MutableLiveData<>(Resource.loading());
    private int requestId;

    public GruposViewModel(@NonNull Application app) { super(app); }

    public LiveData<Resource<List<Models.GrupoDto>>> getGrupos() { return grupos; }

    public void refresh() {
        final int id = ++requestId;
        grupos.setValue(Resource.loading());
        final LiveData<Resource<List<Models.GrupoDto>>> source = repo.listarGrupos();
        source.observeForever(new Observer<Resource<List<Models.GrupoDto>>>() {
            @Override
            public void onChanged(Resource<List<Models.GrupoDto>> res) {
                if (res.status == Resource.Status.LOADING) return;
                source.removeObserver(this);
                if (id == requestId) grupos.setValue(res);
            }
        });
    }

    public LiveData<Resource<Models.GrupoDetalleDto>> crear(String nombre, String descripcion) {
        return repo.crearGrupo(nombre, descripcion);
    }

    public LiveData<Resource<Models.GrupoDetalleDto>> obtener(int id) { return repo.obtenerGrupo(id); }

    public LiveData<Resource<Models.MessageResponse>> agregarMiembro(int grupoId, String email) {
        return repo.agregarMiembro(grupoId, email);
    }

    public LiveData<Resource<Models.MessageResponse>> quitarMiembro(int grupoId, int usuarioId) {
        return repo.quitarMiembro(grupoId, usuarioId);
    }

    public LiveData<Resource<Models.MessageResponse>> eliminar(int grupoId) { return repo.eliminarGrupo(grupoId); }
}
