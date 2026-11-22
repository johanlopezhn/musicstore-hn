package hn.musicstore.app.util;

/** Estado de una operación de red que observan las pantallas. */
public class Resource<T> {
    public enum Status { LOADING, SUCCESS, ERROR }

    public final Status status;
    public final T data;
    public final String message;
    public final int code;

    private Resource(Status status, T data, String message, int code) {
        this.status = status;
        this.data = data;
        this.message = message;
        this.code = code;
    }

    public static <T> Resource<T> loading() { return new Resource<>(Status.LOADING, null, null, 0); }

    public static <T> Resource<T> success(T data) { return new Resource<>(Status.SUCCESS, data, null, 200); }

    public static <T> Resource<T> error(String message, int code) { return new Resource<>(Status.ERROR, null, message, code); }
}
