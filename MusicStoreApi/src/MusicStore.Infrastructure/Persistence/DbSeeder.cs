using Microsoft.EntityFrameworkCore;
using MusicStore.Application.Common.Interfaces;
using MusicStore.Domain.Entities;

namespace MusicStore.Infrastructure.Persistence;

public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db, IPasswordHasher hasher, CancellationToken cancellationToken = default)
    {
        if (await db.Usuarios.AnyAsync(cancellationToken)) return;

        var demo = CrearUsuario(hasher, "Demo MusicStore", "demo@musicstore.hn", "Demo1234", "Usuario",
            "Amante de la música y creador de contenido de prueba.", "Ingeniería en Sistemas");
        var maria = CrearUsuario(hasher, "María López", "maria@musicstore.hn", "Maria1234", "Usuario",
            "Voz y guitarra. Comparto covers en grupo.", "Música");
        var admin = CrearUsuario(hasher, "Administrador", "admin@musicstore.hn", "Admin1234", "Administrador",
            "Cuenta administradora de Music Store HN.", "Administración de Empresas");

        db.Usuarios.AddRange(demo, maria, admin);
        await db.SaveChangesAsync(cancellationToken);

        var grupo = new Grupo
        {
            Nombre = "Favoritos",
            Descripcion = "Grupo de ejemplo para compartir música entre amigos.",
            PropietarioId = demo.Id
        };
        grupo.Miembros.Add(new GrupoMiembro { UsuarioId = demo.Id });
        grupo.Miembros.Add(new GrupoMiembro { UsuarioId = maria.Id });

        db.Grupos.Add(grupo);
        await db.SaveChangesAsync(cancellationToken);
    }

    private static Usuario CrearUsuario(
        IPasswordHasher hasher,
        string nombre,
        string email,
        string password,
        string rol,
        string descripcion,
        string carrera)
    {
        var (hash, salt) = hasher.Hash(password);
        return new Usuario
        {
            Nombre = nombre,
            Email = email,
            PasswordHash = hash,
            PasswordSalt = salt,
            Rol = rol,
        Descripcion = descripcion,
        Carrera = carrera,
        Verificado = true
        };
    }
}
