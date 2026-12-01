package hn.musicstore.app.data;

import android.content.Context;

import java.util.concurrent.TimeUnit;

import hn.musicstore.app.BuildConfig;
import okhttp3.OkHttpClient;
import okhttp3.logging.HttpLoggingInterceptor;
import retrofit2.Retrofit;
import retrofit2.converter.gson.GsonConverterFactory;

/** Crea y comparte los objetos únicos de la app: sesión, cliente HTTP, API y repositorio. */
public final class ServiceLocator {
    private static SessionManager session;
    private static OkHttpClient client;
    private static MusicRepository repository;

    private ServiceLocator() { }

    public static synchronized void init(Context appContext) {
        if (session != null) return;

        session = new SessionManager(appContext);

        // Cliente sin interceptores solo para renovar el token
        OkHttpClient refreshClient = new OkHttpClient.Builder()
                .connectTimeout(30, TimeUnit.SECONDS)
                .readTimeout(30, TimeUnit.SECONDS)
                .writeTimeout(30, TimeUnit.SECONDS)
                .callTimeout(35, TimeUnit.SECONDS)
                .build();
        Retrofit refreshRetrofit = new Retrofit.Builder()
                .baseUrl(BuildConfig.BASE_URL)
                .client(refreshClient)
                .addConverterFactory(GsonConverterFactory.create())
                .build();
        ApiService refreshApi = refreshRetrofit.create(ApiService.class);

        OkHttpClient.Builder builder = new OkHttpClient.Builder()
                .connectTimeout(30, TimeUnit.SECONDS)
                .readTimeout(120, TimeUnit.SECONDS)
                .writeTimeout(120, TimeUnit.SECONDS)
                .addInterceptor(new AuthInterceptor(session))
                .authenticator(new TokenAuthenticator(session, refreshApi));

        if (BuildConfig.DEBUG) {
            // BASIC: solo método, URL y código. Nunca BODY: mostraría contraseñas y tokens en el log
            builder.addInterceptor(new HttpLoggingInterceptor().setLevel(HttpLoggingInterceptor.Level.BASIC));
        }
        client = builder.build();

        ApiService api = new Retrofit.Builder()
                .baseUrl(BuildConfig.BASE_URL)
                .client(client)
                .addConverterFactory(GsonConverterFactory.create())
                .build()
                .create(ApiService.class);

        repository = new MusicRepository(api, session);
    }

    public static SessionManager session() { return session; }

    public static OkHttpClient okHttp() { return client; }

    public static MusicRepository repository() { return repository; }
}
