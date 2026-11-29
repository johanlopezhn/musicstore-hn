using Microsoft.EntityFrameworkCore;
using MusicStore.Domain.Entities;

namespace MusicStore.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Grupo> Grupos => Set<Grupo>();
    public DbSet<GrupoMiembro> GrupoMiembros => Set<GrupoMiembro>();
    public DbSet<Multimedia> Multimedia => Set<Multimedia>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Reporte> Reportes => Set<Reporte>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Usuario>(entity =>
        {
            entity.Property(x => x.Nombre).HasMaxLength(120).IsRequired();
            entity.Property(x => x.Email).HasMaxLength(256).IsRequired();
            entity.HasIndex(x => x.Email).IsUnique();
            entity.Property(x => x.Rol).HasMaxLength(40).IsRequired();
            entity.Property(x => x.Descripcion).HasMaxLength(500);
            entity.Property(x => x.Carrera).HasMaxLength(120);
            entity.Property(x => x.PasswordHash).IsRequired();
            entity.Property(x => x.PasswordSalt).IsRequired();
            entity.Property(x => x.FotoFileName).HasMaxLength(200);

            entity.HasMany(x => x.Multimedia)
                .WithOne(m => m.Autor)
                .HasForeignKey(m => m.AutorId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(x => x.RefreshTokens)
                .WithOne(t => t.Usuario)
                .HasForeignKey(t => t.UsuarioId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Grupo>(entity =>
        {
            entity.Property(x => x.Nombre).HasMaxLength(120).IsRequired();
            entity.Property(x => x.Descripcion).HasMaxLength(500);

            entity.HasOne(x => x.Propietario)
                .WithMany(u => u.GruposPropios)
                .HasForeignKey(x => x.PropietarioId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasMany(x => x.Miembros)
                .WithOne(m => m.Grupo)
                .HasForeignKey(m => m.GrupoId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(x => x.Multimedia)
                .WithOne(m => m.Grupo)
                .HasForeignKey(m => m.GrupoId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<GrupoMiembro>(entity =>
        {
            entity.HasKey(x => new { x.GrupoId, x.UsuarioId });

            entity.HasOne(x => x.Usuario)
                .WithMany(u => u.Membresias)
                .HasForeignKey(x => x.UsuarioId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Multimedia>(entity =>
        {
            entity.Property(x => x.Titulo).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Tipo).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Visibilidad).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Mime).HasMaxLength(120).IsRequired();
            entity.Property(x => x.FileName).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Genero).HasMaxLength(60);
            entity.Property(x => x.Etiquetas).HasMaxLength(300);
            entity.Property(x => x.ThumbnailFileName).HasMaxLength(200);
            entity.HasIndex(x => x.FechaSubida);
            entity.HasIndex(x => x.Genero);
        });

        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.Property(x => x.Token).HasMaxLength(128).IsRequired();
            entity.HasIndex(x => x.Token).IsUnique();
            entity.HasIndex(x => x.Expira);
        });

        modelBuilder.Entity<Reporte>(entity =>
        {
            entity.Property(x => x.Motivo).HasMaxLength(500).IsRequired();
            entity.HasOne(x => x.Multimedia)
                .WithMany()
                .HasForeignKey(x => x.MultimediaId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.ReportadoPor)
                .WithMany()
                .HasForeignKey(x => x.ReportadoPorId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        base.OnModelCreating(modelBuilder);
    }
}
