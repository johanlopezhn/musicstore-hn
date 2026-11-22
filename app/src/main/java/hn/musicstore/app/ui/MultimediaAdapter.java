package hn.musicstore.app.ui;

import android.view.LayoutInflater;
import android.view.ViewGroup;

import androidx.annotation.NonNull;
import androidx.recyclerview.widget.RecyclerView;

import com.bumptech.glide.Glide;

import java.util.ArrayList;
import java.util.List;

import hn.musicstore.app.BuildConfig;
import hn.musicstore.app.R;
import hn.musicstore.app.data.Models;
import hn.musicstore.app.databinding.ItemMultimediaBinding;
import hn.musicstore.app.util.Ui;

public class MultimediaAdapter extends RecyclerView.Adapter<MultimediaAdapter.VH> {

    public interface OnItemClick {
        void onClick(Models.MultimediaDto item);
    }

    private final List<Models.MultimediaDto> items = new ArrayList<>();
    private final OnItemClick listener;

    public MultimediaAdapter(OnItemClick listener) {
        this.listener = listener;
    }

    public void submit(List<Models.MultimediaDto> list) {
        items.clear();
        items.addAll(list);
        notifyDataSetChanged();
    }

    @NonNull
    @Override
    public VH onCreateViewHolder(@NonNull ViewGroup parent, int viewType) {
        return new VH(ItemMultimediaBinding.inflate(LayoutInflater.from(parent.getContext()), parent, false));
    }

    @Override
    public void onBindViewHolder(@NonNull VH h, int position) {
        Models.MultimediaDto item = items.get(position);
        ItemMultimediaBinding b = h.binding;

        b.tvTitulo.setText(item.titulo);
        String visibilidad = "Grupo".equals(item.visibilidad) ? "Grupo" : "Privado";
        b.tvInfo.setText(item.autorNombre + " · " + Ui.date(item.fechaSubida) + " · " + visibilidad);
        b.ivTipo.setImageResource("Video".equals(item.tipo) ? R.drawable.ic_play : R.drawable.ic_audio);

        Glide.with(b.ivAutor)
                .load(BuildConfig.BASE_URL + "api/perfil/" + item.autorId + "/foto")
                .placeholder(R.drawable.ic_person)
                .error(R.drawable.ic_person)
                .into(b.ivAutor);

        b.getRoot().setOnClickListener(v -> listener.onClick(item));
    }

    @Override
    public int getItemCount() { return items.size(); }

    static class VH extends RecyclerView.ViewHolder {
        final ItemMultimediaBinding binding;

        VH(ItemMultimediaBinding binding) {
            super(binding.getRoot());
            this.binding = binding;
        }
    }
}
