# Music Store HN - App Android (Java, MVVM)

Cliente Android del Proyecto 6 (PMO-0602). Consume la API REST de `MusicStoreHN-API` (ASP.NET Core + Azure).

## Cómo abrirla

1. Abrir esta carpeta con **Android Studio** (Koala o más nuevo, JDK 17) y esperar el *Gradle Sync*.
   - Si Studio pide el wrapper de Gradle, aceptar: la versión está en `gradle/wrapper/gradle-wrapper.properties`.
2. En `gradle.properties` cambiar `musicstoreBaseUrl` por la URL de su App Service de Azure (debe terminar en `/`):
   `musicstoreBaseUrl=https://musicstore-api-SUF.azurewebsites.net/`
3. Ejecutar en un celular o emulador (Android 8.0 / API 26 o superior).

**Probar contra la API en su PC (emulador):** correr la API con `dotnet run --urls http://0.0.0.0:5000` y usar
`musicstoreBaseUrl=http://10.0.2.2:5000/`. El HTTP solo se permite hacia `10.0.2.2` (ver `network_security_config.xml`).

### Notificaciones push (opcional)
Crear un proyecto en Firebase, registrar la app con el paquete `hn.musicstore.app`, descargar `google-services.json`
y copiarlo en `app/` (hay una plantilla en `app/google-services.example.json`). Sin ese archivo la app compila y
funciona igual, solo sin notificaciones. En la API hay que cargar `Firebase__CredentialsJson` con el JSON de la
cuenta de servicio: al subir contenido a un grupo se envía el aviso a los tokens FCM de los demás miembros.

### Correo
En producción hay que configurar `Email__Host`, `Email__Port`, `Email__EnableSsl`, `Email__User`,
`Email__Password` y `Email__From` (SMTP). Sin `Email__Host` la API no arranca fuera de Development.
En Development, si no hay SMTP, `LoggingEmailSender` muestra el código/clave temporal solo en la consola.

## Arquitectura: MVVM + Repositorio

```
ui/          Activities, Fragments y adaptadores (solo muestran datos y capturan eventos)
viewmodel/   AuthViewModel, FeedViewModel, GruposViewModel, PerfilViewModel, UploadViewModel
data/        MusicRepository (único acceso a la API), ApiService (Retrofit), SessionManager,
             AuthInterceptor, TokenAuthenticator, ServiceLocator
util/        Resource (LOADING/SUCCESS/ERROR), ApiError, FileUtil, UriRequestBody, Ui
```

Flujo: Pantalla -> ViewModel -> Repositorio -> Retrofit/OkHttp -> API. El resultado vuelve como
`LiveData<Resource<T>>` que la pantalla observa.

## Despliegue en Azure (App Service)
1. Instalar Azure CLI (`winget install -e --id Microsoft.AzureCLI`) e iniciar sesión: `az login`.
2. Desde `MusicStoreApi/`, ejecutar:
   `.\deploy-azure.ps1 -AppName musicstore-hn-TU-SUFIJO -SmtpHost smtp.tu-proveedor.com -SmtpUser USUARIO -SmtpPassword CLAVE -SmtpFrom musicstore@tu-dominio.com`
   (el nombre debe ser globalmente único; el script genera la llave JWT y crea el plan, la app y los App Settings).
3. Verificar `https://<app>.azurewebsites.net/health` y `/swagger`; la base SQLite y los uploads quedan en `/home`.
4. Para habilitar push, agregar `Firebase__CredentialsJson` en *Configuration > Application settings* con el JSON de
   la cuenta de servicio y copiar `google-services.json` en `app/` antes de generar el APK.
5. Actualizar `musicstoreBaseUrl` en `gradle.properties` y `baseUrl` en Postman con la URL pública terminada en `/`.

## Arquitectura de la API
`Domain` (entidades) -> `Application` (casos de uso, DTOs, interfaces de repositorios e `IUnitOfWork`) ->
`Infrastructure` (EF Core, repositorios, SMTP, FCM, almacenamiento) -> `Api` (controladores, JWT y Swagger).
Los servicios de la Application dependen solo de interfaces de repositorio, por eso se prueban con mocks.

## Seguridad de sesión

- **Tokens cifrados** con `EncryptedSharedPreferences` (clave en Android Keystore).
- **AuthInterceptor** agrega `Authorization: Bearer` a cada petición.
- **TokenAuthenticator**: si la API responde 401, renueva el token con el refresh token y repite la petición
  (un solo hilo renueva a la vez). Si el refresh falla, borra la sesión y vuelve al login.
- El refresh token es de un solo uso (la API lo rota en cada renovación).
- El log HTTP en *debug* usa nivel BASIC: nunca registra contraseñas ni tokens.
- Solo HTTPS en producción.

## Funciones

| Pantalla | Qué hace |
|---|---|
| Login / Registro | Validación local, registro con verificación por código del correo |
| Verificar correo | Ingresar el código de 6 dígitos o reenviarlo |
| Olvidé mi contraseña | Pedir código por correo y restablecer |
| Inicio (feed) | Contenido propio y de sus grupos, scroll infinito, pull-to-refresh |
| Reproductor | Streaming con Media3/ExoPlayer, play/pausa, detener, adelantar y retroceder; avisa si da 403 |
| Subir | Elegir un MP3/MP4 o **grabar audio** con el micrófono; privado o compartido con un grupo |
| Grupos | Crear, ver miembros, agregar por correo, quitar, salir y eliminar (según sea propietario) |
| Perfil | Editar nombre, carrera y descripción, foto de perfil, cerrar sesión |
| Notificaciones | Aviso push cuando alguien sube contenido a un grupo |

## Cosas a tener en cuenta

- Los audios grabados salen en formato AAC dentro de un `.mp4`; la API los clasifica como "Video" y el
  reproductor los reproduce igual (solo se ve la pantalla negra con los controles).
- El ícono de la app es uno provisional del sistema: cámbienlo en *File > New > Image Asset*.
- Los ids y versiones de librerías en `app/build.gradle` pueden actualizarse desde Studio si hay avisos.
- Los códigos de verificación y la clave temporal se envían por correo SMTP; nunca se devuelven en la respuesta.
  Expiran a los 10 minutos y son distintos para verificar y para recuperar. Solo en Development, si no hay SMTP,
  se imprimen en la consola de la API (y del mock-api) para probar en local.
- `GET /api/admin/resumen` requiere el rol `Administrador`: con `demo@musicstore.hn` da 403 y con
  `admin@musicstore.hn` da 200 (credenciales del seed). El administrador también lista reportes en
  `GET /api/admin/reportes`, resuelve con `POST /api/admin/reportes/{id}/resolver` (elimina el contenido) y puede
  borrar cualquier contenido con `DELETE /api/admin/multimedia/{id}`. Cualquier usuario autenticado puede reportar
  con `POST /api/multimedia/{id}/reporte`.
- Pruebas manuales sugeridas: login con cada usuario del seed de la API; subir un MP3 privado y verificar que
  el otro usuario no lo ve; subirlo a un grupo y verificar que el otro miembro lo escucha; esperar a que venza
  el access token (30 min) y comprobar que la app lo renueva sola.

## Usuarios de prueba (seed)

| Correo | Contraseña | Rol |
|---|---|---|
| `demo@musicstore.hn` | `Demo1234` | Usuario (propietario del grupo "Favoritos") |
| `maria@musicstore.hn` | `Maria1234` | Usuario (miembro de "Favoritos") |
| `admin@musicstore.hn` | `Admin1234` | Administrador |

## Pruebas y documentación de la API

- `dotnet test MusicStoreApi/tests/MusicStore.Tests/MusicStore.Tests.csproj`: 27 pruebas xUnit; las de
  `RepositoryMockTests` usan mocks del `IUnitOfWork` y de los repositorios, y hay pruebas SQLite en memoria para los
  casos de uso completos. Cubren el rol `Administrador`, el 403 de contenido privado ajeno, el refresh de un solo
  uso, la clave temporal por correo, el push al subir a un grupo y la moderación.
- Colección Postman: `MusicStoreApi/postman/MusicStoreHN.postman_collection.json` (29 peticiones). Ajusta la variable
  `baseUrl` a la URL pública; el login guarda el access token automáticamente.
- `.env.example` en la raíz: variables de entorno de la API (Jwt, conexión SQLite, SMTP y Firebase).
