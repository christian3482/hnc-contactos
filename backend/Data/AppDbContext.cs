using ContactosHNC.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ContactosHNC.Data;

public class AppDbContext : IdentityDbContext<IdentityUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Contacto> Contactos => Set<Contacto>();
    public DbSet<Telefono> Telefonos => Set<Telefono>();
    public DbSet<Correo> Correos => Set<Correo>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        b.Entity<Contacto>(e =>
        {
            e.Property(x => x.Nombres).HasMaxLength(80).IsRequired();
            e.Property(x => x.Apellidos).HasMaxLength(80).IsRequired();
            e.Property(x => x.Dni).HasColumnType("char(8)").IsRequired();
            e.Property(x => x.FotoArchivo).HasMaxLength(64);
            e.Property(x => x.OwnerId).HasMaxLength(450).IsRequired();
            // El mismo DNI no se repite dentro de los contactos de un usuario.
            e.HasIndex(x => new { x.OwnerId, x.Dni }).IsUnique();
            e.HasOne(x => x.Owner).WithMany().HasForeignKey(x => x.OwnerId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Telefono>(e =>
        {
            e.Property(x => x.Numero).HasMaxLength(15).IsRequired();
            e.HasIndex(x => new { x.ContactoId, x.Numero }).IsUnique();
            e.HasOne(x => x.Contacto).WithMany(c => c.Telefonos).HasForeignKey(x => x.ContactoId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Correo>(e =>
        {
            e.Property(x => x.Direccion).HasMaxLength(254).IsRequired();
            e.HasIndex(x => new { x.ContactoId, x.Direccion }).IsUnique();
            e.HasOne(x => x.Contacto).WithMany(c => c.Correos).HasForeignKey(x => x.ContactoId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
