namespace Peluqueria_web.Api.Models;

// Estas clases son las tablas de la base de datos.
// Cada propiedad es una columna.

public enum Rol
{
    Cliente,
    Admin
}

public enum EstadoTurno
{
    Reservado,
    Completado,
    Cancelado
}

public enum EstadoPedido
{
    Pendiente,
    Pagado,
    Enviado,
    Entregado,
    Cancelado
}

public enum TipoEntrega
{
    Retiro, // retira en el local
    Envio   // envío a domicilio
}

public enum MetodoPago
{
    Transferencia, // también desde billeteras virtuales (Ualá, MODO, Naranja X...)
    Efectivo,      // solo al retirar en el local
    MercadoPago    // tarjetas de crédito/débito y dinero en cuenta de Mercado Pago
}

public class Usuario
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Telefono { get; set; }

    // Nunca se guarda la contraseña: solo un "hash" que no se puede revertir.
    public string PasswordHash { get; set; } = string.Empty;

    public Rol Rol { get; set; } = Rol.Cliente;
    public DateTime FechaAlta { get; set; } = DateTime.Now;

    public List<Turno> Turnos { get; set; } = [];
    public List<Pedido> Pedidos { get; set; } = [];
}

// Clientes que cargó el admin sin email (por ejemplo, alguien que llamó por teléfono).
// Se les guarda un email interno, que nunca se muestra, porque el email no puede repetirse.
public static class UsuarioSinEmail
{
    private const string Dominio = "@sin-email.atelier.local";

    public static string Generar() => $"cliente-{Guid.NewGuid():N}{Dominio}";

    public static bool Es(string email) => email.EndsWith(Dominio, StringComparison.OrdinalIgnoreCase);

    public static string? Mostrar(string email) => Es(email) ? null : email;

    // Las cuentas que crea el admin no tienen contraseña: nadie puede entrar con ellas
    // hasta que la persona se registra con ese email y elige la suya.
    public const string SinClave = "!sin-clave";
}

public class Producto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Categoria { get; set; } = string.Empty; // "Cuidado capilar", "Styling", "Herramientas"
    public string Tamanio { get; set; } = string.Empty;   // "250 ml", "1 unidad"
    public decimal Precio { get; set; }
    public string Etiqueta { get; set; } = string.Empty;  // "BEST SELLER", "NUEVO"...
    public string NombreCorto { get; set; } = string.Empty;
    public string Tono { get; set; } = "sand";            // color de la tarjeta en la web
    public int Stock { get; set; }

    // En vez de borrar un producto se lo desactiva,
    // así los pedidos viejos que lo tienen no se rompen.
    public bool Activo { get; set; } = true;
}

public class Servicio
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public decimal Precio { get; set; }
    public int DuracionMinutos { get; set; }
    public bool Activo { get; set; } = true;
}

public class Turno
{
    public int Id { get; set; }

    public int UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;

    public int ServicioId { get; set; }
    public Servicio Servicio { get; set; } = null!;

    public DateTime Inicio { get; set; }
    public DateTime Fin { get; set; }
    public EstadoTurno Estado { get; set; } = EstadoTurno.Reservado;
    public string? Notas { get; set; }
    public DateTime FechaCreacion { get; set; } = DateTime.Now;
}

public class Pedido
{
    public int Id { get; set; }

    public int UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;

    public DateTime Fecha { get; set; } = DateTime.Now;
    public EstadoPedido Estado { get; set; } = EstadoPedido.Pendiente;
    public TipoEntrega Entrega { get; set; } = TipoEntrega.Retiro;
    public MetodoPago MetodoPago { get; set; } = MetodoPago.Transferencia;
    public decimal Subtotal { get; set; }
    public decimal CostoEnvio { get; set; }
    public decimal Total { get; set; }
    public string? DireccionEnvio { get; set; }

    public List<PedidoItem> Items { get; set; } = [];
}

public class PedidoItem
{
    public int Id { get; set; }

    public int PedidoId { get; set; }
    public Pedido Pedido { get; set; } = null!;

    public int ProductoId { get; set; }
    public Producto Producto { get; set; } = null!;

    public int Cantidad { get; set; }

    // Se guarda el precio del momento de la compra,
    // por si después el producto cambia de precio.
    public decimal PrecioUnitario { get; set; }
}
