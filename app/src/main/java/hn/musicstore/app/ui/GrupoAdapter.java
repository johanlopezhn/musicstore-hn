package hn.musicstore.app.ui;

import android.view.LayoutInflater;
import android.view.ViewGroup;

import androidx.annotation.NonNull;
import androidx.recyclerview.widget.RecyclerView;

import java.util.ArrayList;
import java.util.List;

import hn.musicstore.app.data.Models;
import hn.musicstore.app.databinding.ItemGrupoBinding;

public class GrupoAdapter extends RecyclerView.Adapter<GrupoAdapter.VH> {

    public interface OnItemClick {
        void onClick(Models.GrupoDto grupo);
    }

    private final List<Models.GrupoDto> items = new ArrayList<>();
    private final OnItemClick listener;

    public GrupoAdapter(OnItemClick listener) {
        this.listener = listener;
    }

    public void submit(List<Models.GrupoDto> list) {
        items.clear();
        items.addAll(list);
        notifyDataSetChanged();
    }

    @NonNull
    @Override
    public VH onCreateViewHolder(@NonNull ViewGroup parent, int viewType) {
        return new VH(ItemGrupoBinding.inflate(LayoutInflater.from(parent.getContext()), parent, false));
    }

    @Override
    public void onBindViewHolder(@NonNull VH h, int position) {
        Models.GrupoDto g = items.get(position);
        h.binding.tvNombre.setText(g.nombre);
        String miembros = g.totalMiembros == 1 ? "1 miembro" : g.totalMiembros + " miembros";
        h.binding.tvDetalle.setText(g.descripcion == null || g.descripcion.isEmpty()
                ? miembros : g.descripcion + " · " + miembros);
        h.binding.getRoot().setOnClickListener(v -> listener.onClick(g));
    }

    @Override
    public int getItemCount() { return items.size(); }

    static class VH extends RecyclerView.ViewHolder {
        final ItemGrupoBinding binding;

        VH(ItemGrupoBinding binding) {
            super(binding.getRoot());
            this.binding = binding;
        }
    }
}
