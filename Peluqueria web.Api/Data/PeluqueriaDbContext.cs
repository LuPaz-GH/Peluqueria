using Microsoft.EntityFrameworkCore;
using Peluqueria_web.Api.Models;

namespace Peluqueria_web.Api.Data;

public class PeluqueriaDbContext(DbContextOptions<PeluqueriaDbContext> options) : DbContext(options)
{
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Producto> Productos => Set<Producto>();
    public DbSet<Servicio> Servicios => Set<Servicio>();
    public DbSet<Turno> Turnos => Set<Turno>();
    public DbSet<Pedido> Pedidos => Set<Pedido>();
    public DbSet<PedidoItem> PedidoItems => Set<PedidoItem>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // SQLite no sabe sumar ni ordenar "decimal", así que ahí los guardamos como número real.
        // PostgreSQL sí los maneja bien, así que se guardan como decimal exacto.
        if (Database.IsSqlite())
            configurationBuilder.Properties<decimal>().HaveConversion<double>();
        else
            configurationBuilder.Properties<decimal>().HavePrecision(18, 2);

        // Los estados se guardan como texto ("Reservado", "Pagado"...) para que se lean fácil.
        configurationBuilder.Properties<Rol>().HaveConversion<string>();
        configurationBuilder.Properties<EstadoTurno>().HaveConversion<string>();
        configurationBuilder.Properties<EstadoPedido>().HaveConversion<string>();
        configurationBuilder.Properties<TipoEntrega>().HaveConversion<string>();
        configurationBuilder.Properties<MetodoPago>().HaveConversion<string>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Usuario>().HasIndex(u => u.Email).IsUnique();

        modelBuilder.Entity<Turno>().HasIndex(t => t.Inicio);

        modelBuilder.Entity<PedidoItem>()
            .HasOne(i => i.Producto)
            .WithMany()
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Turno>()
            .HasOne(t => t.Servicio)
            .WithMany()
            .OnDelete(DeleteBehavior.Restrict);

        // Datos iniciales: los mismos productos que muestra hoy la web.
        modelBuilder.Entity<Producto>().HasData(
            new Producto { Id = 1, Nombre = "Shampoo Repair", Categoria = "Cuidado capilar", Tamanio = "250 ml", Precio = 28500, Etiqueta = "BEST SELLER", NombreCorto = "Repair", Tono = "sand", Stock = 20 },
            new Producto { Id = 2, Nombre = "Máscara Nutritiva", Categoria = "Cuidado capilar", Tamanio = "200 ml", Precio = 32100, Etiqueta = "FAVORITO", NombreCorto = "Nourish", Tono = "rose", Stock = 15 },
            new Producto { Id = 3, Nombre = "Aceite Lumière", Categoria = "Styling", Tamanio = "50 ml", Precio = 24900, Etiqueta = "NUEVO", NombreCorto = "Lumière", Tono = "sage", Stock = 25 },
            new Producto { Id = 4, Nombre = "Spray Texturizador", Categoria = "Styling", Tamanio = "150 ml", Precio = 21800, Etiqueta = "ESENCIAL", NombreCorto = "Texture", Tono = "blue", Stock = 30 },
            new Producto { Id = 5, Nombre = "Cepillo Sculpt", Categoria = "Herramientas", Tamanio = "1 unidad", Precio = 35900, Etiqueta = "PRO TOOL", NombreCorto = "Sculpt", Tono = "rose", Stock = 10 },
            new Producto { Id = 6, Nombre = "Acondicionador Silk", Categoria = "Cuidado capilar", Tamanio = "250 ml", Precio = 27900, Etiqueta = "RITUAL", NombreCorto = "Silk", Tono = "sand", Stock = 20 }
        );

        // Servicios de ejemplo: cambiá nombres, precios y duraciones por los reales.
        modelBuilder.Entity<Servicio>().HasData(
            new Servicio { Id = 1, Nombre = "Corte", Descripcion = "Corte y peinado", Precio = 18000, DuracionMinutos = 45 },
            new Servicio { Id = 2, Nombre = "Color", Descripcion = "Coloración completa", Precio = 45000, DuracionMinutos = 120 },
            new Servicio { Id = 3, Nombre = "Brushing", Descripcion = "Lavado y brushing", Precio = 12000, DuracionMinutos = 30 },
            new Servicio { Id = 4, Nombre = "Tratamiento", Descripcion = "Tratamiento nutritivo", Precio = 25000, DuracionMinutos = 60 }
        );
    }
}
