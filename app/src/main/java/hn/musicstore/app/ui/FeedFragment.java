package hn.musicstore.app.ui;

import android.content.Intent;
import android.os.Bundle;
import android.view.LayoutInflater;
import android.view.View;
import android.view.ViewGroup;

import androidx.annotation.NonNull;
import androidx.annotation.Nullable;
import androidx.fragment.app.Fragment;
import androidx.lifecycle.ViewModelProvider;
import androidx.recyclerview.widget.LinearLayoutManager;
import androidx.recyclerview.widget.RecyclerView;

import hn.musicstore.app.databinding.FragmentFeedBinding;
import hn.musicstore.app.viewmodel.FeedViewModel;

public class FeedFragment extends Fragment {
    private FragmentFeedBinding b;
    private boolean feedEmpty = true;
    private boolean loading;
    private String errorMsg;

    @Nullable
    @Override
    public View onCreateView(@NonNull LayoutInflater inflater, @Nullable ViewGroup container, @Nullable Bundle state) {
        b = FragmentFeedBinding.inflate(inflater, container, false);
        return b.getRoot();
    }

    @Override
    public void onViewCreated(@NonNull View view, @Nullable Bundle savedInstanceState) {
        super.onViewCreated(view, savedInstanceState);

        // ViewModel de la Activity: así MainActivity puede pedir un refresh tras subir contenido
        FeedViewModel vm = new ViewModelProvider(requireActivity()).get(FeedViewModel.class);

        MultimediaAdapter adapter = new MultimediaAdapter(item -> {
            Intent i = new Intent(requireContext(), PlayerActivity.class);
            i.putExtra(PlayerActivity.EXTRA_ID, item.id);
            i.putExtra(PlayerActivity.EXTRA_TITULO, item.titulo);
            i.putExtra(PlayerActivity.EXTRA_AUTOR, item.autorNombre);
            i.putExtra(PlayerActivity.EXTRA_TIPO, item.tipo);
            startActivity(i);
        });

        LinearLayoutManager layoutManager = new LinearLayoutManager(requireContext());
        b.rvFeed.setLayoutManager(layoutManager);
        b.rvFeed.setAdapter(adapter);

        // Scroll infinito: al acercarse al final se pide la siguiente página
        b.rvFeed.addOnScrollListener(new RecyclerView.OnScrollListener() {
            @Override
            public void onScrolled(@NonNull RecyclerView rv, int dx, int dy) {
                if (dy <= 0) return;
                int last = layoutManager.findLastVisibleItemPosition();
                if (last >= adapter.getItemCount() - 3) vm.loadMore();
            }
        });

        b.swipe.setOnRefreshListener(vm::refresh);
        b.btnRetry.setOnClickListener(v -> vm.refresh());

        vm.getItems().observe(getViewLifecycleOwner(), list -> {
            adapter.submit(list);
            feedEmpty = list.isEmpty();
            updateState();
        });
        vm.getLoading().observe(getViewLifecycleOwner(), value -> {
            loading = Boolean.TRUE.equals(value);
            updateState();
        });
        vm.getError().observe(getViewLifecycleOwner(), msg -> {
            errorMsg = msg;
            updateState();
        });
    }

    private void updateState() {
        if (b == null) return;
        b.swipe.setRefreshing(loading);
        boolean failed = errorMsg != null;
        b.llMessage.setVisibility(!loading && (failed || feedEmpty) ? View.VISIBLE : View.GONE);
        b.tvEmpty.setVisibility(failed ? View.GONE : View.VISIBLE);
        b.tvError.setVisibility(failed ? View.VISIBLE : View.GONE);
        b.btnRetry.setVisibility(failed ? View.VISIBLE : View.GONE);
    }

    @Override
    public void onDestroyView() {
        super.onDestroyView();
        b = null;
    }
}
