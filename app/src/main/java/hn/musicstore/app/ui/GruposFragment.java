package hn.musicstore.app.ui;

import android.content.Intent;
import android.os.Bundle;
import android.view.LayoutInflater;
import android.view.View;
import android.view.ViewGroup;
import android.widget.EditText;

import androidx.annotation.NonNull;
import androidx.annotation.Nullable;
import androidx.appcompat.app.AlertDialog;
import androidx.fragment.app.Fragment;
import androidx.lifecycle.ViewModelProvider;
import androidx.recyclerview.widget.LinearLayoutManager;

import hn.musicstore.app.R;
import hn.musicstore.app.databinding.FragmentGruposBinding;
import hn.musicstore.app.util.Resource;
import hn.musicstore.app.util.Ui;
import hn.musicstore.app.viewmodel.GruposViewModel;

public class GruposFragment extends Fragment {
    private FragmentGruposBinding b;
    private GruposViewModel vm;
    private GrupoAdapter adapter;

    @Nullable
    @Override
    public View onCreateView(@NonNull LayoutInflater inflater, @Nullable ViewGroup container, @Nullable Bundle state) {
        b = FragmentGruposBinding.inflate(inflater, container, false);
        return b.getRoot();
    }

    @Override
    public void onViewCreated(@NonNull View view, @Nullable Bundle savedInstanceState) {
        super.onViewCreated(view, savedInstanceState);
        vm = new ViewModelProvider(this).get(GruposViewModel.class);

        adapter = new GrupoAdapter(grupo -> {
            Intent i = new Intent(requireContext(), GrupoDetalleActivity.class);
            i.putExtra(GrupoDetalleActivity.EXTRA_GRUPO_ID, grupo.id);
            startActivity(i);
        });
        b.rvGrupos.setLayoutManager(new LinearLayoutManager(requireContext()));
        b.rvGrupos.setAdapter(adapter);

        b.btnNuevoGrupo.setOnClickListener(v -> showCreateDialog());
        b.btnRetry.setOnClickListener(v -> vm.refresh());

        vm.getGrupos().observe(getViewLifecycleOwner(), res -> {
            if (b == null) return;
            if (res.status == Resource.Status.LOADING) {
                b.llMessage.setVisibility(View.GONE);
                return;
            }
            if (res.status == Resource.Status.SUCCESS && res.data != null) {
                adapter.submit(res.data);
                b.tvEmpty.setVisibility(res.data.isEmpty() ? View.VISIBLE : View.GONE);
                b.tvError.setVisibility(View.GONE);
                b.btnRetry.setVisibility(View.GONE);
                b.llMessage.setVisibility(res.data.isEmpty() ? View.VISIBLE : View.GONE);
            } else {
                b.tvEmpty.setVisibility(View.GONE);
                b.tvError.setText(res.message != null ? res.message : getString(R.string.load_error));
                b.tvError.setVisibility(View.VISIBLE);
                b.btnRetry.setVisibility(View.VISIBLE);
                b.llMessage.setVisibility(View.VISIBLE);
            }
        });
    }

    @Override
    public void onResume() {
        super.onResume();
        vm.refresh();
    }

    private void showCreateDialog() {
        EditText input = new EditText(requireContext());
        input.setHint("Nombre del grupo");
        new AlertDialog.Builder(requireContext())
                .setTitle("Nuevo grupo")
                .setView(input)
                .setPositiveButton("Crear", (d, w) -> {
                    String nombre = Ui.text(input);
                    if (nombre.length() < 2) {
                        Ui.toast(requireContext(), "El nombre es muy corto");
                        return;
                    }
                    vm.crear(nombre, null).observe(getViewLifecycleOwner(), res -> {
                        if (res.status == Resource.Status.LOADING) return;
                        if (res.status == Resource.Status.SUCCESS) vm.refresh();
                        else Ui.toast(requireContext(), res.message);
                    });
                })
                .setNegativeButton("Cancelar", null)
                .show();
    }

    @Override
    public void onDestroyView() {
        super.onDestroyView();
        b = null;
    }
}
