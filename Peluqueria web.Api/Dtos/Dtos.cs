using System.ComponentModel.DataAnnotations;
using Peluqueria_web.Api.Models;

namespace Peluqueria_web.Api.Dtos;

// Los DTO son lo que la API recibe y devuelve.
// Están separados de las entidades para no exponer cosas como PasswordHash.

// ---------- Usuarios y login ----------

public record RegistroDto(
    [Required, StringLength(100)] string Nombre,
    [Required, EmailAddress] string Email,
    [Required, MinLength(6)] string Password,
    [Phone] string? Telefono);

public record LoginDto(
    [Required, EmailAddress] string Email,
    [Required] string Password);

public record UsuarioDto(int Id, string Nombre, string Email, string? Telefono, string Rol);

public record LoginRespuestaDto(string Token, DateTime Expira, UsuarioDto Usuario);

// ---------- Productos ----------

public record ProductoDto(
    int Id, string Nombre, string Categoria, string Tamanio, decimal Precio,
    string Etiqueta, string NombreCorto, string Tono, int Stock, bool Activo);

public record GuardarProductoDto(
    [Required, StringLength(100)] string Nombre,
    [Required, StringLength(50)] string Categoria,
    [StringLength(30)] string? Tamanio,
    [Range(0, 100_000_000)] decimal Precio,
    [StringLength(30)] string? Etiqueta,
    [StringLength(30)] string? NombreCorto,
    [StringLength(20)] string? Tono,
    [Range(0, 1_000_000)] int Stock,
    bool Activo = true);

// ---------- Servicios ----------

public record ServicioDto(int Id, string Nombre, string Descripcion, decimal Precio, int DuracionMinutos, bool Activo);

public record GuardarServicioDto(
    [Required, StringLength(100)] string Nombre,
    [StringLength(300)] string? Descripcion,
    [Range(0, 100_000_000)] decimal Precio,
    [Range(5, 600)] int DuracionMinutos,
    bool Activo = true);

// ---------- Turnos ----------

public record CrearTurnoDto(
    [Range(1, int.MaxValue)] int ServicioId,
    DateTime Inicio,
    [StringLength(300)] string? Notas);

public record TurnoDto(
    int Id, int UsuarioId, string Cliente, int ServicioId, string Servicio,
    DateTime Inicio, DateTime Fin, string Estado, string? Notas, string? Telefono);

public record CambiarEstadoTurnoDto(EstadoTurno Estado);

// El admin da un turno: o elige un cliente (UsuarioId) o carga uno nuevo (NuevoNombre, NuevoTelefono, NuevoEmail).
public record DarTurnoDto(
    [Range(1, int.MaxValue)] int ServicioId,
    DateTime Inicio,
    [StringLength(300)] string? Notas,
    int? UsuarioId,
    [StringLength(100)] string? NuevoNombre,
    [StringLength(30)] string? NuevoTelefono,
    [EmailAddress] string? NuevoEmail);

// DiasAbiertos: 0 = domingo, 1 = lunes ... 6 = sábado
public record HorarioDto(string Apertura, string Cierre, List<int> DiasAbiertos);

// ---------- Pedidos ----------

public record ItemPedidoDto(
    [Range(1, int.MaxValue)] int ProductoId,
    [Range(1, 100)] int Cantidad);

public record CrearPedidoDto(
    [Required, MinLength(1)] List<ItemPedidoDto> Items,
    [StringLength(300)] string? DireccionEnvio,
    TipoEntrega Entrega = TipoEntrega.Retiro,
    MetodoPago MetodoPago = MetodoPago.Transferencia);

public record PedidoItemDto(int ProductoId, string Producto, int Cantidad, decimal PrecioUnitario, decimal Subtotal);

public record PedidoDto(
    int Id, int UsuarioId, string Cliente, DateTime Fecha, string Estado,
    string Entrega, string MetodoPago, decimal Subtotal, decimal CostoEnvio, decimal Total,
    string? DireccionEnvio, List<PedidoItemDto> Items);

// Lo que la web necesita saber para armar la pantalla de compra.
public record OpcionesTiendaDto(
    decimal CostoEnvio, decimal EnvioGratisDesde, string AliasTransferencia, string TitularCuenta, bool MercadoPagoDisponible);

public record LinkPagoDto(string Url);

public record ConfirmarPagoDto([Required, StringLength(30)] string PagoId);

public record ResultadoPagoDto(string EstadoPago, PedidoDto Pedido);

// ---------- Configuración de la tienda (admin) ----------

public record ConfigTiendaDto(
    decimal CostoEnvio, decimal EnvioGratisDesde, string AliasTransferencia, string TitularCuenta, bool MercadoPagoConfigurado);

public record GuardarConfigTiendaDto(
    [Range(0, 10_000_000)] decimal CostoEnvio,
    [Range(0, 100_000_000)] decimal EnvioGratisDesde,
    [Required, StringLength(60)] string AliasTransferencia,
    [Required, StringLength(100)] string TitularCuenta);

public record CambiarEstadoPedidoDto(EstadoPedido Estado);
