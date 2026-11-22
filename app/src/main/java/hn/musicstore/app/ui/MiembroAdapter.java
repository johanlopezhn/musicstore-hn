package hn.musicstore.app.ui;

import android.view.LayoutInflater;
import android.view.View;
import android.view.ViewGroup;

import androidx.annotation.NonNull;
import androidx.recyclerview.widget.RecyclerView;

import java.util.ArrayList;
import java.util.List;

import hn.musicstore.app.data.Models;
import hn.musicstore.app.databinding.ItemMiembroBinding;

public class MiembroAdapter extends RecyclerView.Adapter<MiembroAdapter.VH> {

    public interface OnRemove {
        void onRemove(Models.MiembroDto miembro);
    }

    private final List<Models.MiembroDto> items = new ArrayList<>();
    private final OnRemove listener;
    private boolean canRemove;
    private int ownerId;

    public MiembroAdapter(OnRemove listener) {
        this.listener = listener;
    }

    public void submit(List<Models.MiembroDto> list, boolean canRemove, int ownerId) {
        items.clear();
        items.addAll(list);
        this.canRemove = canRemove;
        this.ownerId = ownerId;
        notifyDataSetChanged();
    }

    @NonNull
    @Override
    public VH onCreateViewHolder(@NonNull ViewGroup parent, int viewType) {
        return new VH(ItemMiembroBinding.inflate(LayoutInflater.from(parent.getContext()), parent, false));
    }

    @Override
    public void onBindViewHolder(@NonNull VH h, int position) {
        Models.MiembroDto m = items.get(position);
        boolean isOwner = m.usuarioId == ownerId;
        h.binding.tvNombre.setText(isOwner ? m.nombre + " (propietario)" : m.nombre);
        h.binding.tvEmail.setText(m.email);
        // El propietario no se puede quitar del grupo
        h.binding.btnQuitar.setVisibility(canRemove && !isOwner ? View.VISIBLE : View.GONE);
        h.binding.btnQuitar.setOnClickListener(v -> listener.onRemove(m));
    }

    @Override
    public int getItemCount() { return items.size(); }

    static class VH extends RecyclerView.ViewHolder {
        final ItemMiembroBinding binding;

        VH(ItemMiembroBinding binding) {
            super(binding.getRoot());
            this.binding = binding;
        }
    }
}
