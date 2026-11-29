package hn.musicstore.app.viewmodel;

import android.app.Application;
import android.net.Uri;

import androidx.annotation.NonNull;
import androidx.lifecycle.AndroidViewModel;
import androidx.lifecycle.LiveData;

import java.util.List;

import hn.musicstore.app.data.Models;
import hn.musicstore.app.data.MusicRepository;
import hn.musicstore.app.data.ServiceLocator;
import hn.musicstore.app.util.Resource;

public class UploadViewModel extends AndroidViewModel {
    private final MusicRepository repo = ServiceLocator.repository();

    public UploadViewModel(@NonNull Application app) { super(app); }

    public LiveData<Resource<List<Models.GrupoDto>>> grupos() { return repo.listarGrupos(); }

    public LiveData<Resource<Models.MultimediaDto>> subir(Uri uri, String fileName, String mime, long size,
                                                            String titulo, String visibilidad, Integer grupoId,
                                                            String genero, String etiquetas, Uri miniatura,
                                                            Double latitud, Double longitud) {
        return repo.subir(getApplication(), uri, fileName, mime, size, titulo, visibilidad, grupoId,
                genero, etiquetas, miniatura, latitud, longitud);
    }
}
