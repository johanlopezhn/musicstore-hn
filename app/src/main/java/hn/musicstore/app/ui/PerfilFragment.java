package hn.musicstore.app.ui;

import android.app.AlertDialog;
import android.content.Intent;
import android.net.Uri;
import android.os.Bundle;
import android.view.LayoutInflater;
import android.view.View;
import android.view.ViewGroup;

import androidx.activity.result.ActivityResultLauncher;
import androidx.activity.result.contract.ActivityResultContracts;
import androidx.annotation.NonNull;
import androidx.annotation.Nullable;
import androidx.core.content.FileProvider;
import androidx.fragment.app.Fragment;
import androidx.lifecycle.ViewModelProvider;

import com.bumptech.glide.Glide;
import com.bumptech.glide.signature.ObjectKey;

import java.io.File;

import hn.musicstore.app.BuildConfig;
import hn.musicstore.app.R;
import hn.musicstore.app.data.Models;
import hn.musicstore.app.data.ServiceLocator;
import hn.musicstore.app.databinding.FragmentPerfilBinding;
import hn.musicstore.app.util.Resource;
import hn.musicstore.app.util.Ui;
import hn.musicstore.app.viewmodel.PerfilViewModel;

public class PerfilFragment extends Fragment {
    private FragmentPerfilBinding b;
    private PerfilViewModel vm;
    private long photoVersion = System.currentTimeMillis();

    private final ActivityResultLauncher<String> pickPhoto = registerForActivityResult(
            new ActivityResultContracts.GetContent(), this::uploadPhoto);

    private Uri cameraUri;
    private final ActivityResultLauncher<Uri> takePhoto = registerForActivityResult(
            new ActivityResultContracts.TakePicture(), ok -> {
                if (Boolean.TRUE.equals(ok)) uploadPhoto(cameraUri);
            });

    @Nullable
    @Override
    public View onCreateView(@NonNull LayoutInflater inflater, @Nullable ViewGroup container, @Nullable Bundle state) {
        b = FragmentPerfilBinding.inflate(inflater, container, false);
        return b.getRoot();
    }

    @Override
    public void onViewCreated(@NonNull View view, @Nullable Bundle savedInstanceState) {
        super.onViewCreated(view, savedInstanceState);
        vm = new ViewModelProvider(this).get(PerfilViewModel.class);

        b.btnCambiarFoto.setOnClickListener(v -> new AlertDialog.Builder(requireContext())
                .setTitle(R.string.change_photo)
                .setItems(new CharSequence[]{getString(R.string.gallery), getString(R.string.camera)},
                        (dialog, which) -> {
                            if (which == 0) pickPhoto.launch("image/*");
                            else abrirCamara();
                        })
                .show());
        b.btnGuardar.setOnClickListener(v -> save());
        b.btnLogout.setOnClickListener(v -> vm.logout(() -> {
            Intent i = new Intent(requireContext(), LoginActivity.class);
            i.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK | Intent.FLAG_ACTIVITY_CLEAR_TASK);
            startActivity(i);
        }));

        load();
    }

    private void load() {
        b.progress.setVisibility(View.VISIBLE);
        vm.cargar().observe(getViewLifecycleOwner(), res -> {
            if (res.status == Resource.Status.LOADING || b == null) return;
            b.progress.setVisibility(View.GONE);
            if (res.status == Resource.Status.SUCCESS && res.data != null) {
                show(res.data);
            } else {
                Ui.toast(requireContext(), res.message);
            }
        });
    }

    private void show(Models.UsuarioDto u) {
        b.etNombre.setText(u.nombre);
        b.etCarrera.setText(u.carrera == null ? "" : u.carrera);
        b.etDescripcion.setText(u.descripcion == null ? "" : u.descripcion);
        b.tvEmail.setText(u.email);
        b.tvRol.setText(u.rol);
        loadPhoto(u);
    }

    private void loadPhoto(Models.UsuarioDto u) {
        if (!u.tieneFoto) {
            b.ivFoto.setImageResource(R.drawable.ic_person);
            return;
        }
        // La foto es privada: Glide la descarga con el cliente que agrega el token
        Glide.with(this)
                .load(BuildConfig.BASE_URL + "api/perfil/" + ServiceLocator.session().getUserId() + "/foto")
                .signature(new ObjectKey(photoVersion))
                .placeholder(R.drawable.ic_person)
                .error(R.drawable.ic_person)
                .into(b.ivFoto);
    }

    private void save() {
        String nombre = Ui.text(b.etNombre);
        if (nombre.length() < 2) {
            Ui.toast(requireContext(), "Escribe tu nombre");
            return;
        }
        b.progress.setVisibility(View.VISIBLE);
        vm.guardar(nombre, Ui.text(b.etDescripcion), Ui.text(b.etCarrera)).observe(getViewLifecycleOwner(), res -> {
            if (res.status == Resource.Status.LOADING || b == null) return;
            b.progress.setVisibility(View.GONE);
            Ui.toast(requireContext(), res.status == Resource.Status.SUCCESS ? "Perfil actualizado" : res.message);
        });
    }

    private void abrirCamara() {
        File archivo = new File(requireContext().getCacheDir(),
                "foto_perfil_" + System.currentTimeMillis() + ".jpg");
        cameraUri = FileProvider.getUriForFile(requireContext(),
                BuildConfig.APPLICATION_ID + ".fileprovider", archivo);
        takePhoto.launch(cameraUri);
    }

    private void uploadPhoto(@Nullable Uri uri) {
        if (uri == null) return;
        b.progress.setVisibility(View.VISIBLE);
        vm.cambiarFoto(uri).observe(getViewLifecycleOwner(), res -> {
            if (res.status == Resource.Status.LOADING || b == null) return;
            b.progress.setVisibility(View.GONE);
            if (res.status == Resource.Status.SUCCESS && res.data != null) {
                photoVersion = System.currentTimeMillis();   // fuerza a Glide a descargar la foto nueva
                loadPhoto(res.data);
                Ui.toast(requireContext(), "Foto actualizada");
            } else {
                Ui.toast(requireContext(), res.message);
            }
        });
    }

    @Override
    public void onDestroyView() {
        super.onDestroyView();
        b = null;
    }
}
