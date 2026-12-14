namespace Peluqueria_web.Shared.Services;

// Lo que devuelve la API, del lado de la web.
// Tienen los mismos nombres que los DTO del proyecto Peluqueria web.Api.

public record Usuario(int Id, string Nombre, string Email, string? Telefono, string Rol)
{
    public bool EsAdmin => Rol == "Admin";
}

public record LoginRespuesta(string Token, DateTime Expira, Usuario Usuario);

public record Producto(
    int Id, string Nombre, string Categoria, string Tamanio, decimal Precio,
    string Etiqueta, string NombreCorto, string Tono, int Stock, bool Activo);

public record Servicio(int Id, string Nombre, string Descripcion, decimal Precio, int DuracionMinutos, bool Activo);

public record Turno(
    int Id, int UsuarioId, string Cliente, int ServicioId, string Servicio,
    DateTime Inicio, DateTime Fin, string Estado, string? Notas, string? Telefono = null);

// DiasAbiertos: 0 = domingo, 1 = lunes ... 6 = sábado
public record HorarioAtencion(string Apertura, string Cierre, List<int> DiasAbiertos)
{
    public bool AbreEl(DateOnly dia) => DiasAbiertos.Contains((int)dia.DayOfWeek);
}

public record PedidoItem(int ProductoId, string Producto, int Cantidad, decimal PrecioUnitario, decimal Subtotal);

public record Pedido(
    int Id, int UsuarioId, string Cliente, DateTime Fecha, string Estado,
    string Entrega, string MetodoPago, decimal Subtotal, decimal CostoEnvio, decimal Total,
    string? DireccionEnvio, List<PedidoItem> Items);

public record OpcionesTienda(
    decimal CostoEnvio, decimal EnvioGratisDesde, string AliasTransferencia, string TitularCuenta, bool MercadoPagoDisponible)
{
    public decimal CalcularEnvio(decimal subtotal) => subtotal >= EnvioGratisDesde ? 0 : CostoEnvio;
}

public record LinkPago(string Url);

// EstadoPago: approved (aprobado), pending / in_process (en proceso), rejected (rechazado)...
public record ResultadoPago(string EstadoPago, Pedido Pedido);

public record ConfigTienda(
    decimal CostoEnvio, decimal EnvioGratisDesde, string AliasTransferencia, string TitularCuenta, bool MercadoPagoConfigurado);

public class ConfigTiendaForm
{
    public decimal CostoEnvio { get; set; }
    public decimal EnvioGratisDesde { get; set; }
    public string AliasTransferencia { get; set; } = "";
    public string TitularCuenta { get; set; } = "";

    public static ConfigTiendaForm Desde(ConfigTienda c) => new()
    {
        CostoEnvio = c.CostoEnvio, EnvioGratisDesde = c.EnvioGratisDesde,
        AliasTransferencia = c.AliasTransferencia, TitularCuenta = c.TitularCuenta,
    };
}

// Formularios del panel de administración (se pueden editar campo por campo).
public class ProductoForm
{
    public string Nombre { get; set; } = "";
    public string Categoria { get; set; } = "Cuidado capilar";
    public string? Tamanio { get; set; }
    public decimal Precio { get; set; }
    public string? Etiqueta { get; set; }
    public string? NombreCorto { get; set; }
    public string? Tono { get; set; } = "sand";
    public int Stock { get; set; }
    public bool Activo { get; set; } = true;

    public static ProductoForm Desde(Producto p) => new()
    {
        Nombre = p.Nombre, Categoria = p.Categoria, Tamanio = p.Tamanio, Precio = p.Precio,
        Etiqueta = p.Etiqueta, NombreCorto = p.NombreCorto, Tono = p.Tono, Stock = p.Stock, Activo = p.Activo,
    };
}

public class ServicioForm
{
    public string Nombre { get; set; } = "";
    public string? Descripcion { get; set; }
    public decimal Precio { get; set; }
    public int DuracionMinutos { get; set; } = 30;
    public bool Activo { get; set; } = true;

    public static ServicioForm Desde(Servicio s) => new()
    {
        Nombre = s.Nombre, Descripcion = s.Descripcion, Precio = s.Precio,
        DuracionMinutos = s.DuracionMinutos, Activo = s.Activo,
    };
}

// Resultado de llamar a la API: o trae el dato, o trae un mensaje de error para mostrar.
public record Resultado<T>(T? Dato, string? Error)
{
    public bool Ok => Error is null;
}
