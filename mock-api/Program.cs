using System.Security.Cryptography;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls(Environment.GetEnvironmentVariable("MUSICSTORE_URL") ?? "http://0.0.0.0:5000");
builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = 512L * 1024 * 1024);

var app = builder.Build();

// ---------- Estado en memoria (se reinicia al cerrar la API) ----------
var gate = new object();
var root = builder.Environment.ContentRootPath;
var uploadsDir = Path.Combine(root, "uploads");
Directory.CreateDirectory(uploadsDir);

var users = new List<User>();
var groups = new List<Group>();
var media = new List<Media>();
var accessTokens = new Dictionary<string, int>();
var refreshTokens = new Dictionary<string, int>();
var codes = new Dictionary<string, (string Codigo, DateTime Expira, string Proposito)>();

int nextUserId = 1, nextGroupId = 1, nextMediaId = 1;

User SeedUser(string nombre, string email, string password, string rol)
{
    var u = new User
    {
        Id = nextUserId++,
        Nombre = nombre,
        Email = email.ToLowerInvariant(),
        Password = password,
        Rol = rol,
        Descripcion = "",
        Verificado = true
    };
    users.Add(u);
    return u;
}

var demo = SeedUser("Demo", "demo@musicstore.hn", "Demo1234", "Usuario");
SeedUser("María", "maria@musicstore.hn", "Maria1234", "Usuario");
SeedUser("Admin", "admin@musicstore.hn", "Admin1234", "Administrador");

var grupoDemo = new Group
{
    Id = nextGroupId++,
    Nombre = "Favoritos",
    Descripcion = "Grupo de ejemplo",
    PropietarioId = demo.Id,
    Miembros = new List<int> { demo.Id }
};
groups.Add(grupoDemo);

// ---------- Utilidades ----------
object Msg(string m) => new { message = m };
IResult Err(int code, string m) => Results.Json(new { message = m }, statusCode: code);

string NuevoCodigo() => RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");

void EnviarCodigo(string email, string codigo, string proposito)
{
    Console.WriteLine($"[DEV] Codigo de verificacion ({proposito}) para {email}: {codigo}");
}

bool CodigoValido(string email, string? codigo, string proposito)
{
    if (string.IsNullOrWhiteSpace(codigo) || codigo.Trim().Length != 6) return false;
    if (!codes.TryGetValue(email, out var entry)) return false;
    if (entry.Proposito != proposito || DateTime.UtcNow > entry.Expira) return false;
    return entry.Codigo == codigo.Trim();
}

object UserDto(User u) => new
{
    id = u.Id,
    nombre = u.Nombre,
    email = u.Email,
    rol = u.Rol,
    descripcion = u.Descripcion ?? "",
    tieneFoto = u.FotoFile != null && File.Exists(Path.Combine(uploadsDir, u.FotoFile)),
    verificado = u.Verificado
};

object MediaDto(Media m)
{
    var autor = users.FirstOrDefault(u => u.Id == m.AutorId);
    return new
    {
        id = m.Id,
        titulo = m.Titulo,
        tipo = m.Tipo,
        visibilidad = m.Visibilidad,
        grupoId = m.GrupoId,
        autorId = m.AutorId,
        autorNombre = autor?.Nombre ?? "Usuario",
        fechaSubida = m.Fecha.ToString("yyyy-MM-ddTHH:mm:ssZ")
    };
}

User? Current(HttpContext ctx)
{
    var header = ctx.Request.Headers.Authorization.ToString();
    if (string.IsNullOrWhiteSpace(header) || !header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        return null;
    var token = header.Substring(7).Trim();
    lock (gate)
    {
        if (!accessTokens.TryGetValue(token, out var id)) return null;
        return users.FirstOrDefault(u => u.Id == id);
    }
}

object AuthPayload(User u)
{
    var access = Guid.NewGuid().ToString("N");
    var refresh = Guid.NewGuid().ToString("N");
    lock (gate)
    {
        accessTokens[access] = u.Id;
        refreshTokens[refresh] = u.Id;
    }
    return new { accessToken = access, refreshToken = refresh, expiraEnMinutos = 30, usuario = UserDto(u) };
}

bool IsMember(int userId, int groupId)
{
    lock (gate)
    {
        return groups.Any(g => g.Id == groupId && g.Miembros.Contains(userId));
    }
}

Group? FindGroup(int id)
{
    lock (gate) { return groups.FirstOrDefault(g => g.Id == id); }
}

object GroupDto(Group g) => new
{
    id = g.Id,
    nombre = g.Nombre,
    descripcion = g.Descripcion ?? "",
    propietarioId = g.PropietarioId,
    totalMiembros = g.Miembros.Count
};

object GroupDetail(Group g)
{
    var miembros = g.Miembros
        .Select(id => users.FirstOrDefault(u => u.Id == id))
        .Where(u => u != null)
        .Select(u => new
        {
            usuarioId = u!.Id,
            nombre = u.Nombre,
            email = u.Email,
            fechaUnion = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ")
        })
        .ToList();
    return new
    {
        id = g.Id,
        nombre = g.Nombre,
        descripcion = g.Descripcion ?? "",
        propietarioId = g.PropietarioId,
        miembros
    };
}

// ---------- Raíz / salud ----------
app.MapGet("/", () => Results.Text("MusicStore Mock API OK"));

// ---------- Auth ----------
app.MapPost("/api/auth/register", (RegisterReq req) =>
{
    var email = (req.email ?? "").Trim().ToLowerInvariant();
    var password = req.password ?? "";
    if (email.Length == 0 || !email.Contains('@'))
        return Err(400, "El correo no es válido");
    if (password.Length < 6)
        return Err(400, "La contraseña debe tener al menos 6 caracteres");

    lock (gate)
    {
        if (users.Any(u => u.Email == email))
            return Err(400, "Ya existe una cuenta con ese correo");

        var u = new User
        {
            Id = nextUserId++,
            Nombre = string.IsNullOrWhiteSpace(req.nombre) ? "Usuario" : req.nombre!.Trim(),
            Email = email,
            Password = password,
            Rol = "Usuario",
            Descripcion = "",
            Verificado = false
        };
        users.Add(u);
        var codigo = NuevoCodigo();
        codes[email] = (codigo, DateTime.UtcNow.AddMinutes(10), "verify");
        EnviarCodigo(email, codigo, "verify");
    }
    return Results.Json(Msg("Registro exitoso. Enviamos un código de verificación a tu correo electrónico."));
});

app.MapPost("/api/auth/verify-email", (VerifyEmailReq req) =>
{
    var email = (req.email ?? "").Trim().ToLowerInvariant();
    User? u;
    lock (gate) { u = users.FirstOrDefault(x => x.Email == email); }
    if (u == null) return Err(404, "No existe una cuenta con ese correo");

    lock (gate)
    {
        if (!CodigoValido(email, req.codigo, "verify"))
            return Err(400, "El código de verificación no es válido o expiró");
        u.Verificado = true;
        codes.Remove(email);
    }
    return Results.Json(Msg("Cuenta verificada correctamente"));
});

app.MapPost("/api/auth/resend-verification", (EmailReq req) =>
{
    var email = (req.email ?? "").Trim().ToLowerInvariant();
    const string mensaje = "Si el correo existe y aún no está verificado, enviamos un nuevo código.";
    lock (gate)
    {
        var u = users.FirstOrDefault(x => x.Email == email);
        if (u == null || u.Verificado) return Results.Json(Msg(mensaje));
        var codigo = NuevoCodigo();
        codes[email] = (codigo, DateTime.UtcNow.AddMinutes(10), "verify");
        EnviarCodigo(email, codigo, "verify");
    }
    return Results.Json(Msg(mensaje));
});

app.MapPost("/api/auth/login", (LoginReq req) =>
{
    var email = (req.email ?? "").Trim().ToLowerInvariant();
    var password = req.password ?? "";
    User? u;
    lock (gate) { u = users.FirstOrDefault(x => x.Email == email); }

    if (u == null || u.Password != password)
        return Err(401, "Correo o contraseña incorrectos");
    if (!u.Verificado)
        return Err(403, "Debes verificar tu correo antes de iniciar sesión");

    return Results.Json(AuthPayload(u));
});

app.MapPost("/api/auth/refresh", (RefreshReq req) =>
{
    var token = (req.refreshToken ?? "").Trim();
    User? u;
    lock (gate)
    {
        if (!refreshTokens.TryGetValue(token, out var userId))
            return Err(401, "El refresh token no es válido");
        refreshTokens.Remove(token);   // rotación: un solo uso
        u = users.FirstOrDefault(x => x.Id == userId);
    }
    if (u == null) return Err(401, "El refresh token no es válido");
    return Results.Json(AuthPayload(u));
});

app.MapPost("/api/auth/forgot-password", (EmailReq req) =>
{
    var email = (req.email ?? "").Trim().ToLowerInvariant();
    lock (gate)
    {
        if (users.Any(x => x.Email == email))
        {
            var codigo = NuevoCodigo();
            codes[email] = (codigo, DateTime.UtcNow.AddMinutes(10), "reset");
            EnviarCodigo(email, codigo, "reset");
        }
    }
    return Results.Json(Msg("Si el correo existe, enviamos un código de recuperación a tu correo electrónico."));
});

app.MapPost("/api/auth/reset-password", (ResetPasswordReq req) =>
{
    var email = (req.email ?? "").Trim().ToLowerInvariant();
    User? u;
    lock (gate) { u = users.FirstOrDefault(x => x.Email == email); }
    if (u == null) return Err(404, "No existe una cuenta con ese correo");
    if (string.IsNullOrEmpty(req.nuevaPassword) || req.nuevaPassword.Length < 6)
        return Err(400, "La nueva contraseña es muy corta");

    lock (gate)
    {
        if (!CodigoValido(email, req.codigo, "reset"))
            return Err(400, "El código de recuperación no es válido o expiró");
        u.Password = req.nuevaPassword!;
        u.Verificado = true;
        codes.Remove(email);
        foreach (var t in refreshTokens.Where(t => t.Value == u.Id).Select(t => t.Key).ToList())
            refreshTokens.Remove(t);
    }
    return Results.Json(Msg("Contraseña actualizada"));
});

app.MapPost("/api/auth/logout", (RefreshReq req) =>
{
    var token = (req.refreshToken ?? "").Trim();
    lock (gate) { refreshTokens.Remove(token); }
    return Results.Json(Msg("Sesión cerrada"));
});

// ---------- Perfil ----------
app.MapGet("/api/perfil", (HttpContext ctx) =>
{
    var u = Current(ctx);
    if (u == null) return Err(401, "No autorizado");
    return Results.Json(UserDto(u));
});

app.MapPut("/api/perfil", (HttpContext ctx, UpdatePerfilReq req) =>
{
    var u = Current(ctx);
    if (u == null) return Err(401, "No autorizado");
    lock (gate)
    {
        if (!string.IsNullOrWhiteSpace(req.nombre)) u.Nombre = req.nombre!.Trim();
        u.Descripcion = req.descripcion ?? "";
    }
    return Results.Json(UserDto(u));
});

app.MapPut("/api/perfil/foto", async (HttpContext ctx) =>
{
    var u = Current(ctx);
    if (u == null) return Err(401, "No autorizado");

    var form = await ctx.Request.ReadFormAsync();
    var file = form.Files.GetFile("archivo");
    if (file == null || file.Length == 0) return Err(400, "No se recibió la imagen");

    var ext = Path.GetExtension(file.FileName);
    if (string.IsNullOrEmpty(ext)) ext = ".jpg";
    var fileName = $"avatar_{u.Id}{ext}";
    var path = Path.Combine(uploadsDir, fileName);
    await using (var fs = File.Create(path)) { await file.CopyToAsync(fs); }

    lock (gate) { u.FotoFile = fileName; }
    return Results.Json(UserDto(u));
});

app.MapGet("/api/perfil/{id:int}/foto", (int id) =>
{
    User? u;
    lock (gate) { u = users.FirstOrDefault(x => x.Id == id); }
    if (u?.FotoFile == null) return Results.NotFound();
    var path = Path.Combine(uploadsDir, u.FotoFile);
    if (!File.Exists(path)) return Results.NotFound();
    var mime = u.FotoFile.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ? "image/png" : "image/jpeg";
    return Results.File(path, contentType: mime);
});

app.MapPut("/api/perfil/fcm-token", (HttpContext ctx, FcmTokenReq req) =>
{
    var u = Current(ctx);
    if (u == null) return Err(401, "No autorizado");
    lock (gate) { u.Fcm = req.fcmToken; }
    return Results.Json(Msg("Token actualizado"));
});

// ---------- Grupos ----------
app.MapGet("/api/grupos", (HttpContext ctx) =>
{
    var u = Current(ctx);
    if (u == null) return Err(401, "No autorizado");
    lock (gate)
    {
        var lista = groups
            .Where(g => g.PropietarioId == u.Id || g.Miembros.Contains(u.Id))
            .Select(GroupDto)
            .ToList();
        return Results.Json(lista);
    }
});

app.MapPost("/api/grupos", (HttpContext ctx, CrearGrupoReq req) =>
{
    var u = Current(ctx);
    if (u == null) return Err(401, "No autorizado");
    if (string.IsNullOrWhiteSpace(req.nombre)) return Err(400, "El nombre es obligatorio");

    Group g;
    lock (gate)
    {
        g = new Group
        {
            Id = nextGroupId++,
            Nombre = req.nombre!.Trim(),
            Descripcion = req.descripcion ?? "",
            PropietarioId = u.Id,
            Miembros = new List<int> { u.Id }
        };
        groups.Add(g);
    }
    return Results.Json(GroupDetail(g));
});

app.MapGet("/api/grupos/{id:int}", (HttpContext ctx, int id) =>
{
    var u = Current(ctx);
    if (u == null) return Err(401, "No autorizado");
    var g = FindGroup(id);
    if (g == null) return Err(404, "El grupo no existe");
    if (g.PropietarioId != u.Id && !g.Miembros.Contains(u.Id))
        return Err(403, "No tienes permiso para ver este grupo");
    return Results.Json(GroupDetail(g));
});

app.MapPost("/api/grupos/{id:int}/miembros", (HttpContext ctx, int id, AgregarMiembroReq req) =>
{
    var u = Current(ctx);
    if (u == null) return Err(401, "No autorizado");
    var g = FindGroup(id);
    if (g == null) return Err(404, "El grupo no existe");
    if (g.PropietarioId != u.Id) return Err(403, "Solo el propietario puede agregar miembros");

    var email = (req.email ?? "").Trim().ToLowerInvariant();
    User? nuevo;
    lock (gate) { nuevo = users.FirstOrDefault(x => x.Email == email); }
    if (nuevo == null) return Err(404, "No existe un usuario con ese correo");

    lock (gate)
    {
        if (g.Miembros.Contains(nuevo.Id)) return Err(400, "Ese usuario ya es miembro del grupo");
        g.Miembros.Add(nuevo.Id);
    }
    return Results.Json(Msg("Miembro agregado"));
});

app.MapDelete("/api/grupos/{id:int}/miembros/{usuarioId:int}", (HttpContext ctx, int id, int usuarioId) =>
{
    var u = Current(ctx);
    if (u == null) return Err(401, "No autorizado");
    var g = FindGroup(id);
    if (g == null) return Err(404, "El grupo no existe");
    if (u.Id != usuarioId && g.PropietarioId != u.Id)
        return Err(403, "No tienes permiso para quitar a ese miembro");
    if (usuarioId == g.PropietarioId)
        return Err(400, "El propietario no se puede quitar del grupo");

    lock (gate) { g.Miembros.Remove(usuarioId); }
    return Results.Json(Msg(u.Id == usuarioId ? "Saliste del grupo" : "Miembro eliminado"));
});

app.MapDelete("/api/grupos/{id:int}", (HttpContext ctx, int id) =>
{
    var u = Current(ctx);
    if (u == null) return Err(401, "No autorizado");
    var g = FindGroup(id);
    if (g == null) return Err(404, "El grupo no existe");
    if (g.PropietarioId != u.Id) return Err(403, "Solo el propietario puede eliminar el grupo");

    lock (gate)
    {
        groups.Remove(g);
        foreach (var m in media.Where(m => m.GrupoId == id))
        {
            m.GrupoId = null;
            m.Visibilidad = "Privado";
        }
    }
    return Results.Json(Msg("Grupo eliminado"));
});

// ---------- Multimedia ----------
app.MapPost("/api/multimedia", async (HttpContext ctx) =>
{
    var u = Current(ctx);
    if (u == null) return Err(401, "No autorizado");

    var form = await ctx.Request.ReadFormAsync();
    var file = form.Files.GetFile("archivo");
    if (file == null || file.Length == 0) return Err(400, "No se recibió el archivo");

    var titulo = form["titulo"].ToString();
    if (string.IsNullOrWhiteSpace(titulo)) titulo = file.FileName;

    var visibilidad = form["visibilidad"].ToString();
    if (visibilidad != "Grupo") visibilidad = "Privado";

    int? grupoId = null;
    var grupoRaw = form["grupoId"].ToString();
    if (visibilidad == "Grupo" && int.TryParse(grupoRaw, out var gid))
    {
        var g = FindGroup(gid);
        if (g == null) return Err(400, "El grupo no existe");
        if (g.PropietarioId != u.Id && !g.Miembros.Contains(u.Id))
            return Err(403, "No perteneces a ese grupo");
        grupoId = gid;
    }

    var tipo = (file.ContentType ?? "").StartsWith("video", StringComparison.OrdinalIgnoreCase) ? "Video" : "Audio";
    var ext = Path.GetExtension(file.FileName);
    if (string.IsNullOrEmpty(ext)) ext = tipo == "Video" ? ".mp4" : ".mp3";

    Media m;
    string path;
    lock (gate)
    {
        m = new Media
        {
            Id = nextMediaId++,
            Titulo = titulo.Trim(),
            Tipo = tipo,
            Visibilidad = visibilidad,
            GrupoId = grupoId,
            AutorId = u.Id,
            Fecha = DateTime.UtcNow,
            FileName = "",
            Mime = file.ContentType ?? (tipo == "Video" ? "video/mp4" : "audio/mpeg")
        };
        m.FileName = $"media_{m.Id}{ext}";
        path = Path.Combine(uploadsDir, m.FileName);
        media.Add(m);
    }

    await using (var fs = File.Create(path)) { await file.CopyToAsync(fs); }
    return Results.Json(MediaDto(m));
});

app.MapPatch("/api/multimedia/{id:int}/visibilidad", (HttpContext ctx, int id, CambiarVisibilidadReq req) =>
{
    var u = Current(ctx);
    if (u == null) return Err(401, "No autorizado");
    Media? m;
    lock (gate) { m = media.FirstOrDefault(x => x.Id == id); }
    if (m == null) return Err(404, "El contenido no existe");
    if (m.AutorId != u.Id) return Err(403, "Solo el autor puede cambiar la visibilidad");

    var vis = string.Equals(req.visibilidad, "Grupo", StringComparison.OrdinalIgnoreCase) ? "Grupo" : "Privado";
    int? grupoId = null;
    if (vis == "Grupo")
    {
        if (req.grupoId == null) return Err(400, "Debes elegir un grupo");
        var g = FindGroup(req.grupoId.Value);
        if (g == null || (g.PropietarioId != u.Id && !g.Miembros.Contains(u.Id)))
            return Err(403, "No perteneces a ese grupo");
        grupoId = req.grupoId.Value;
    }

    lock (gate) { m.Visibilidad = vis; m.GrupoId = grupoId; }
    return Results.Json(MediaDto(m));
});

app.MapDelete("/api/multimedia/{id:int}", (HttpContext ctx, int id) =>
{
    var u = Current(ctx);
    if (u == null) return Err(401, "No autorizado");
    Media? m;
    lock (gate) { m = media.FirstOrDefault(x => x.Id == id); }
    if (m == null) return Err(404, "El contenido no existe");
    if (m.AutorId != u.Id) return Err(403, "Solo el autor puede eliminar este contenido");

    lock (gate) { media.Remove(m); }
    var path = Path.Combine(uploadsDir, m.FileName);
    if (File.Exists(path)) File.Delete(path);
    return Results.Json(Msg("Contenido eliminado"));
});

app.MapGet("/api/multimedia/{id:int}/stream", (HttpContext ctx, int id) =>
{
    var u = Current(ctx);
    if (u == null) return Err(401, "No autorizado");
    Media? m;
    lock (gate) { m = media.FirstOrDefault(x => x.Id == id); }
    if (m == null) return Err(404, "El contenido no existe");

    var permitido = m.AutorId == u.Id
        || (m.Visibilidad == "Grupo" && m.GrupoId != null && IsMember(u.Id, m.GrupoId.Value));
    if (!permitido) return Err(403, "No tienes permiso para reproducir este contenido");

    var path = Path.Combine(uploadsDir, m.FileName);
    if (!File.Exists(path)) return Err(404, "El archivo ya no existe");
    return Results.File(path, contentType: m.Mime, enableRangeProcessing: true);
});

// ---------- Feed ----------
app.MapGet("/api/feed", (HttpContext ctx) =>
{
    var u = Current(ctx);
    if (u == null) return Err(401, "No autorizado");

    var page = 1;
    var pageSize = 20;
    if (int.TryParse(ctx.Request.Query["page"], out var p) && p > 0) page = p;
    if (int.TryParse(ctx.Request.Query["pageSize"], out var ps) && ps > 0) pageSize = ps;

    int? grupoId = null;
    if (int.TryParse(ctx.Request.Query["grupoId"], out var gid))
    {
        var g = FindGroup(gid);
        if (g == null || (g.PropietarioId != u.Id && !g.Miembros.Contains(u.Id)))
            return Err(403, "No perteneces a ese grupo");
        grupoId = gid;
    }

    List<object> items;
    int total;
    lock (gate)
    {
        var misGrupos = groups.Where(g => g.Miembros.Contains(u.Id) || g.PropietarioId == u.Id)
                              .Select(g => g.Id)
                              .ToHashSet();

        var visibles = media
            .Where(m => (grupoId == null || m.GrupoId == grupoId.Value)
                        && (m.AutorId == u.Id
                            || (m.Visibilidad == "Grupo" && m.GrupoId != null && misGrupos.Contains(m.GrupoId.Value))))
            .OrderByDescending(m => m.Fecha)
            .ToList();

        total = visibles.Count;
        items = visibles.Skip((page - 1) * pageSize).Take(pageSize).Select(MediaDto).ToList();
    }

    return Results.Json(new { items, page, pageSize, total });
});

// ---------- Administración ----------
app.MapGet("/api/admin/resumen", (HttpContext ctx) =>
{
    var u = Current(ctx);
    if (u == null) return Err(401, "No autorizado");
    if (u.Rol != "Administrador") return Err(403, "Requiere rol Administrador");
    lock (gate)
    {
        return Results.Json(new { totalUsuarios = users.Count, totalGrupos = groups.Count, totalMultimedia = media.Count });
    }
});

app.Run();

// ---------- Estado ----------
class User
{
    public int Id;
    public string Nombre = "";
    public string Email = "";
    public string Password = "";
    public string Rol = "Usuario";
    public string? Descripcion;
    public bool Verificado;
    public string? FotoFile;
    public string? Fcm;
}

class Group
{
    public int Id;
    public string Nombre = "";
    public string? Descripcion;
    public int PropietarioId;
    public List<int> Miembros = new();
}

class Media
{
    public int Id;
    public string Titulo = "";
    public string Tipo = "Audio";
    public string Visibilidad = "Privado";
    public int? GrupoId;
    public int AutorId;
    public DateTime Fecha;
    public string FileName = "";
    public string Mime = "application/octet-stream";
}

record RegisterReq(string? nombre, string? email, string? password);
record VerifyEmailReq(string? email, string? codigo);
record EmailReq(string? email);
record LoginReq(string? email, string? password, string? fcmToken);
record RefreshReq(string? refreshToken);
record ResetPasswordReq(string? email, string? codigo, string? nuevaPassword);
record UpdatePerfilReq(string? nombre, string? descripcion);
record FcmTokenReq(string? fcmToken);
record CambiarVisibilidadReq(string? visibilidad, int? grupoId);
record CrearGrupoReq(string? nombre, string? descripcion);
record AgregarMiembroReq(string? email);
