using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MusicStore.Application.Common.Interfaces;
using MusicStore.Infrastructure.Persistence;

namespace MusicStore.Infrastructure.Notifications;

/// <summary>Envía notificaciones usando la API HTTP v1 de FCM (sin dependencias extra).</summary>
public sealed class FirebasePushNotifier : IPushNotifier, IDisposable
{
    private const string TokenUrl = "https://oauth2.googleapis.com/token";
    private const string Scope = "https://www.googleapis.com/auth/firebase.messaging";

    private readonly AppDbContext _db;
    private readonly FirebaseOptions _options;
    private readonly ILogger<FirebasePushNotifier> _logger;
    private readonly HttpClient _http = new();
    private readonly SemaphoreSlim _gate = new(1, 1);

    private RSA? _rsa;
    private string _clientEmail = string.Empty;
    private string _projectId = string.Empty;
    private string? _accessToken;
    private DateTime _tokenExpira = DateTime.MinValue;
    private bool _inicializado;

    public FirebasePushNotifier(AppDbContext db, FirebaseOptions options, ILogger<FirebasePushNotifier> logger)
    {
        _db = db;
        _options = options;
        _logger = logger;
    }

    public async Task NotifyNewGroupContentAsync(
        int grupoId,
        int autorId,
        int multimediaId,
        string titulo,
        CancellationToken cancellationToken)
    {
        try
        {
            await _gate.WaitAsync(cancellationToken);
            try
            {
                Inicializar();

                var tokens = await _db.GrupoMiembros
                    .Where(m => m.GrupoId == grupoId
                                && m.UsuarioId != autorId
                                && m.Usuario.FcmToken != null
                                && m.Usuario.FcmToken != "")
                    .Select(m => m.Usuario.FcmToken!)
                    .Distinct()
                    .ToListAsync(cancellationToken);

                if (tokens.Count == 0) return;

                var nombreGrupo = await _db.Grupos
                    .Where(g => g.Id == grupoId)
                    .Select(g => g.Nombre)
                    .FirstOrDefaultAsync(cancellationToken) ?? "el grupo";
                var nombreAutor = await _db.Usuarios
                    .Where(u => u.Id == autorId)
                    .Select(u => u.Nombre)
                    .FirstOrDefaultAsync(cancellationToken) ?? "Un usuario";

                var accessToken = await ObtenerAccessTokenAsync(cancellationToken);
                for (var i = 0; i < tokens.Count; i += 500)
                {
                    await EnviarLoteAsync(
                        tokens.Skip(i).Take(500).ToList(),
                        accessToken,
                        nombreGrupo,
                        nombreAutor,
                        titulo,
                        grupoId,
                        multimediaId,
                        cancellationToken);
                }

                _logger.LogInformation("Push enviado a {Total} miembros del grupo {GrupoId}", tokens.Count, grupoId);
            }
            finally
            {
                _gate.Release();
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo enviar la notificación push del grupo {GrupoId}", grupoId);
        }
    }

    private void Inicializar()
    {
        if (_inicializado) return;

        using var doc = JsonDocument.Parse(_options.CredentialsJson);
        var raiz = doc.RootElement;
        _clientEmail = raiz.GetProperty("client_email").GetString() ?? string.Empty;
        _projectId = raiz.GetProperty("project_id").GetString() ?? string.Empty;
        var privateKey = raiz.GetProperty("private_key").GetString() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(_clientEmail) || string.IsNullOrWhiteSpace(_projectId) || string.IsNullOrWhiteSpace(privateKey))
            throw new InvalidOperationException("Firebase:CredentialsJson no es una cuenta de servicio válida");

        _rsa = RSA.Create();
        _rsa.ImportFromPem(privateKey);
        _inicializado = true;
    }

    private async Task<string> ObtenerAccessTokenAsync(CancellationToken cancellationToken)
    {
        if (_accessToken is not null && DateTime.UtcNow < _tokenExpira) return _accessToken;

        var jwt = CrearJwt();
        var contenido = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "urn:ietf:params:oauth:grant-type:jwt-bearer",
            ["assertion"] = jwt
        });

        var respuesta = await _http.PostAsync(TokenUrl, contenido, cancellationToken);
        var cuerpo = await respuesta.Content.ReadAsStringAsync(cancellationToken);
        if (!respuesta.IsSuccessStatusCode)
            throw new InvalidOperationException($"Firebase OAuth devolvió {(int)respuesta.StatusCode}: {cuerpo}");

        using var doc = JsonDocument.Parse(cuerpo);
        _accessToken = doc.RootElement.GetProperty("access_token").GetString()
            ?? throw new InvalidOperationException("Firebase OAuth no devolvió access_token");
        var expiraEn = doc.RootElement.GetProperty("expires_in").GetInt32();
        _tokenExpira = DateTime.UtcNow.AddSeconds(Math.Max(60, expiraEn - 60));
        return _accessToken;
    }

    private string CrearJwt()
    {
        var ahora = DateTimeOffset.UtcNow;
        var header = new { alg = "RS256", typ = "JWT" };
        var payload = new
        {
            iss = _clientEmail,
            scope = Scope,
            aud = TokenUrl,
            iat = ahora.ToUnixTimeSeconds(),
            exp = ahora.AddMinutes(50).ToUnixTimeSeconds()
        };

        var firmar = $"{Codificar(JsonSerializer.SerializeToUtf8Bytes(header))}.{Codificar(JsonSerializer.SerializeToUtf8Bytes(payload))}";
        var firma = _rsa!.SignData(Encoding.ASCII.GetBytes(firmar), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        return $"{firmar}.{Codificar(firma)}";
    }

    private static string Codificar(byte[] datos)
        => Convert.ToBase64String(datos).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private async Task EnviarLoteAsync(
        List<string> tokens,
        string accessToken,
        string nombreGrupo,
        string nombreAutor,
        string titulo,
        int grupoId,
        int multimediaId,
        CancellationToken cancellationToken)
    {
        var mensaje = new
        {
            message = new
            {
                tokens,
                notification = new
                {
                    title = $"Nuevo contenido en {nombreGrupo}",
                    body = $"{nombreAutor} subió «{titulo}»"
                },
                data = new
                {
                    tipo = "nuevo_contenido",
                    grupoId = grupoId.ToString(),
                    multimediaId = multimediaId.ToString()
                },
                android = new { notification = new { channelId = "grupos" } }
            }
        };

        var request = new HttpRequestMessage(HttpMethod.Post, $"https://fcm.googleapis.com/v1/projects/{_projectId}/messages:send")
        {
            Content = new StringContent(JsonSerializer.Serialize(mensaje), Encoding.UTF8, "application/json")
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        var respuesta = await _http.SendAsync(request, cancellationToken);
        if (!respuesta.IsSuccessStatusCode)
        {
            var cuerpo = await respuesta.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogWarning("FCM devolvió {(StatusCode)}: {Cuerpo}", (int)respuesta.StatusCode, cuerpo);
        }
    }

    public void Dispose()
    {
        _rsa?.Dispose();
        _http.Dispose();
        _gate.Dispose();
    }
}
