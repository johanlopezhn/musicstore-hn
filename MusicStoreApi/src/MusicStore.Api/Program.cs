using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using MusicStore.Api.Middleware;
using MusicStore.Application;
using MusicStore.Application.Common.Interfaces;
using MusicStore.Infrastructure;
using MusicStore.Infrastructure.Persistence;
using MusicStore.Infrastructure.Security;

var builder = WebApplication.CreateBuilder(args);

var jwt = JwtOptions.FromConfiguration(builder.Configuration);
builder.Services.AddSingleton(jwt);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration, builder.Environment.IsDevelopment());

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Music Store HN API",
        Version = "v1",
        Description = "API REST para grabar, subir, reproducir y compartir audio y video con privacidad y grupos."
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Ingresa el access token JWT. Ejemplo: Bearer {token}"
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });
builder.Services.AddAuthorization();

builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 220L * 1024 * 1024;
});
builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = 220L * 1024 * 1024;
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.EnsureCreatedAsync();

    var existeColumnaCarrera = await db.Database
        .SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM pragma_table_info('Usuarios') WHERE name = 'Carrera'")
        .FirstAsync();
    if (existeColumnaCarrera == 0)
        await db.Database.ExecuteSqlRawAsync("ALTER TABLE \"Usuarios\" ADD COLUMN \"Carrera\" TEXT NULL");

    var columnasMultimedia = (await db.Database
        .SqlQueryRaw<string>("SELECT name FROM pragma_table_info('Multimedia')")
        .ToListAsync())
        .ToHashSet(StringComparer.OrdinalIgnoreCase);
    foreach (var (columna, tipo) in new[]
    {
        ("Genero", "TEXT"), ("Etiquetas", "TEXT"), ("ThumbnailFileName", "TEXT"),
        ("Latitud", "REAL"), ("Longitud", "REAL")
    })
    {
        if (!columnasMultimedia.Contains(columna))
        {
            var sql = "ALTER TABLE \"Multimedia\" ADD COLUMN \"" + columna + "\" " + tipo + " NULL";
            await db.Database.ExecuteSqlRawAsync(sql);
        }
    }

    var existeTablaReportes = await db.Database
        .SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM sqlite_master WHERE type = 'table' AND name = 'Reportes'")
        .FirstAsync();
    if (existeTablaReportes == 0)
    {
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE "Reportes" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_Reportes" PRIMARY KEY AUTOINCREMENT,
                "Motivo" TEXT NOT NULL,
                "Fecha" TEXT NOT NULL,
                "Resuelto" INTEGER NOT NULL,
                "MultimediaId" INTEGER NOT NULL,
                "ReportadoPorId" INTEGER NOT NULL,
                CONSTRAINT "FK_Reportes_Multimedia_MultimediaId" FOREIGN KEY ("MultimediaId") REFERENCES "Multimedia" ("Id") ON DELETE CASCADE,
                CONSTRAINT "FK_Reportes_Usuarios_ReportadoPorId" FOREIGN KEY ("ReportadoPorId") REFERENCES "Usuarios" ("Id") ON DELETE CASCADE
            )
            """);
    }

    var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
    await DbSeeder.SeedAsync(db, hasher);
}

app.UseMiddleware<ExceptionMiddleware>();
app.UseSwagger();
app.UseSwaggerUI();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/", () => Results.Text("MusicStore API OK"));
app.MapGet("/health", () => Results.Ok(new { status = "ok", timeUtc = DateTime.UtcNow }));

app.Run();
