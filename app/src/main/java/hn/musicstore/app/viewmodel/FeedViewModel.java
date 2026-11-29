package hn.musicstore.app.viewmodel;

import android.app.Application;

import androidx.annotation.NonNull;
import androidx.lifecycle.AndroidViewModel;
import androidx.lifecycle.LiveData;
import androidx.lifecycle.MutableLiveData;
import androidx.lifecycle.Observer;

import java.util.ArrayList;
import java.util.List;

import hn.musicstore.app.data.Models;
import hn.musicstore.app.data.MusicRepository;
import hn.musicstore.app.data.ServiceLocator;
import hn.musicstore.app.util.Resource;

/** Feed paginado: carga de a 20 elementos conforme el usuario baja (scroll infinito). */
public class FeedViewModel extends AndroidViewModel {
    private static final int PAGE_SIZE = 20;

    private final MusicRepository repo = ServiceLocator.repository();
    private final MutableLiveData<List<Models.MultimediaDto>> items = new MutableLiveData<>(new ArrayList<>());
    private final MutableLiveData<Boolean> loading = new MutableLiveData<>(false);
    private final MutableLiveData<String> error = new MutableLiveData<>();

    private int page = 0;
    private boolean hasMore = true;
    private String genero;
    private String etiqueta;
    private String desde;
    private int requestId;

    public FeedViewModel(@NonNull Application app) {
        super(app);
        loadNext(true);
    }

    public LiveData<List<Models.MultimediaDto>> getItems() { return items; }

    public LiveData<Boolean> getLoading() { return loading; }

    public LiveData<String> getError() { return error; }

    public void refresh() { loadNext(true); }

    public void loadMore() { loadNext(false); }

    public void aplicarFiltros(String genero, String etiqueta, String desde) {
        this.genero = genero;
        this.etiqueta = etiqueta;
        this.desde = desde;
        refresh();
    }

    private void loadNext(boolean reset) {
        if (!reset && Boolean.TRUE.equals(loading.getValue())) return;
        final int id = ++requestId;
        if (reset) {
            page = 0;
            hasMore = true;
        }
        if (!hasMore) return;

        loading.setValue(true);
        error.setValue(null);
        final LiveData<Resource<Models.PagedResult<Models.MultimediaDto>>> source =
                repo.feed(page + 1, PAGE_SIZE, genero, etiqueta, desde);
        source.observeForever(new Observer<Resource<Models.PagedResult<Models.MultimediaDto>>>() {
            @Override
            public void onChanged(Resource<Models.PagedResult<Models.MultimediaDto>> res) {
                if (res.status == Resource.Status.LOADING) return;
                source.removeObserver(this);
                if (id != requestId) return;
                loading.setValue(false);

                if (res.status == Resource.Status.SUCCESS && res.data != null && res.data.items != null) {
                    List<Models.MultimediaDto> current = new ArrayList<>();
                    if (!reset && items.getValue() != null) current.addAll(items.getValue());
                    current.addAll(res.data.items);
                    items.setValue(current);
                    page = res.data.page;
                    hasMore = current.size() < res.data.total;
                } else {
                    error.setValue(res.message);
                }
            }
        });
    }
}
