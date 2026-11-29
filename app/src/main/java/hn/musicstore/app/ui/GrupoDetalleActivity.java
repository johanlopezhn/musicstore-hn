package hn.musicstore.app.ui;

import android.os.Bundle;
import android.view.View;
import android.widget.EditText;

import androidx.appcompat.app.AlertDialog;
import androidx.appcompat.app.AppCompatActivity;
import androidx.lifecycle.ViewModelProvider;
import androidx.recyclerview.widget.LinearLayoutManager;

import hn.musicstore.app.data.Models;
import hn.musicstore.app.data.ServiceLocator;
import hn.musicstore.app.databinding.ActivityGrupoDetalleBinding;
import hn.musicstore.app.util.Resource;
import hn.musicstore.app.util.Ui;
import hn.musicstore.app.viewmodel.GruposViewModel;

public class GrupoDetalleActivity extends AppCompatActivity {
    public static final String EXTRA_GRUPO_ID = "grupoId";

    private ActivityGrupoDetalleBinding b;
    private GruposViewModel vm;
    private MiembroAdapter adapter;
    private int grupoId;

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        b = ActivityGrupoDetalleBinding.inflate(getLayoutInflater());
        setContentView(b.getRoot());
        vm = new ViewModelProvider(this).get(GruposViewModel.class);

        b.btnBack.setOnClickListener(v -> finish());

        grupoId = getIntent().getIntExtra(EXTRA_GRUPO_ID, -1);
        if (grupoId < 0) {
            finish();
            return;
        }

        adapter = new MiembroAdapter(this::confirmRemove);
        b.rvMiembros.setLayoutManager(new LinearLayoutManager(this));
        b.rvMiembros.setAdapter(adapter);

        b.btnAgregar.setOnClickListener(v -> showAddDialog());
        b.btnSalir.setOnClickListener(v -> confirm("¿Salir del grupo?", () ->
                run(vm.quitarMiembro(grupoId, ServiceLocator.session().getUserId()), true)));
        b.btnEliminar.setOnClickListener(v -> confirm("¿Eliminar el grupo? Su contenido pasará a privado.", () ->
                run(vm.eliminar(grupoId), true)));

        load();
    }

    private void load() {
        b.progress.setVisibility(View.VISIBLE);
        vm.obtener(grupoId).observe(this, res -> {
            if (res.status == Resource.Status.LOADING) return;
            b.progress.setVisibility(View.GONE);
            if (res.status == Resource.Status.SUCCESS && res.data != null) {
                show(res.data);
            } else {
                Ui.toast(this, res.message);
                finish();
            }
        });
    }

    private void show(Models.GrupoDetalleDto g) {
        boolean owner = g.propietarioId == ServiceLocator.session().getUserId();
        b.tvNombre.setText(g.nombre);
        b.tvDescripcion.setText(g.descripcion == null ? "" : g.descripcion);
        adapter.submit(g.miembros, owner, g.propietarioId);

        // El propietario gestiona miembros y puede eliminar; los demás solo pueden salir
        b.btnAgregar.setVisibility(owner ? View.VISIBLE : View.GONE);
        b.btnEliminar.setVisibility(owner ? View.VISIBLE : View.GONE);
        b.btnSalir.setVisibility(owner ? View.GONE : View.VISIBLE);
    }

    private void showAddDialog() {
        EditText input = new EditText(this);
        input.setHint("Correo del usuario");
        input.setInputType(android.text.InputType.TYPE_TEXT_VARIATION_EMAIL_ADDRESS);
        new AlertDialog.Builder(this)
                .setTitle("Agregar miembro")
                .setView(input)
                .setPositiveButton("Agregar", (d, w) -> {
                    String email = Ui.text(input);
                    if (email.isEmpty()) return;
                    run(vm.agregarMiembro(grupoId, email), false);
                })
                .setNegativeButton("Cancelar", null)
                .show();
    }

    private void confirmRemove(Models.MiembroDto miembro) {
        confirm("¿Quitar a " + miembro.nombre + " del grupo?", () ->
                run(vm.quitarMiembro(grupoId, miembro.usuarioId), false));
    }

    private void confirm(String message, Runnable onYes) {
        new AlertDialog.Builder(this)
                .setMessage(message)
                .setPositiveButton("Sí", (d, w) -> onYes.run())
                .setNegativeButton("No", null)
                .show();
    }

    /** Ejecuta una acción; al terminar cierra la pantalla (salir/eliminar) o recarga el grupo. */
    private void run(androidx.lifecycle.LiveData<Resource<Models.MessageResponse>> action, boolean closeAfter) {
        b.progress.setVisibility(View.VISIBLE);
        action.observe(this, res -> {
            if (res.status == Resource.Status.LOADING) return;
            b.progress.setVisibility(View.GONE);
            if (res.status == Resource.Status.SUCCESS) {
                if (res.data != null) Ui.toast(this, res.data.message);
                if (closeAfter) finish(); else load();
            } else {
                Ui.toast(this, res.message);
            }
        });
    }
}
