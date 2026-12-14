using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Peluqueria_web.Shared.Services;

// Todas las llamadas a la API de la peluquería pasan por acá.
public class ApiClient(HttpClient http, SesionService sesion)
{
    // ---------- Cuenta ----------
    public Task<Resultado<LoginRespuesta>> LoginAsync(string email, string password) =>
        EnviarAsync<LoginRespuesta>(HttpMethod.Post, "api/auth/login", new { email, password });

    public Task<Resultado<LoginRespuesta>> RegistroAsync(string nombre, string email, string password, string? telefono) =>
        EnviarAsync<LoginRespuesta>(HttpMethod.Post, "api/auth/registro",
            new { nombre, email, password, telefono = string.IsNullOrWhiteSpace(telefono) ? null : telefono });

    public Task<Resultado<List<Usuario>>> UsuariosAsync() => EnviarAsync<List<Usuario>>(HttpMethod.Get, "api/auth/usuarios");

    // ---------- Productos ----------
    public Task<Resultado<List<Producto>>> ProductosAsync(bool incluirInactivos = false) =>
        EnviarAsync<List<Producto>>(HttpMethod.Get, $"api/productos?incluirInactivos={incluirInactivos}");

    public Task<Resultado<Producto>> CrearProductoAsync(ProductoForm form) =>
        EnviarAsync<Producto>(HttpMethod.Post, "api/productos", form);

    public Task<Resultado<Producto>> EditarProductoAsync(int id, ProductoForm form) =>
        EnviarAsync<Producto>(HttpMethod.Put, $"api/productos/{id}", form);

    // ---------- Servicios ----------
    public Task<Resultado<List<Servicio>>> ServiciosAsync(bool incluirInactivos = false) =>
        EnviarAsync<List<Servicio>>(HttpMethod.Get, $"api/servicios?incluirInactivos={incluirInactivos}");

    public Task<Resultado<Servicio>> CrearServicioAsync(ServicioForm form) =>
        EnviarAsync<Servicio>(HttpMethod.Post, "api/servicios", form);

    public Task<Resultado<Servicio>> EditarServicioAsync(int id, ServicioForm form) =>
        EnviarAsync<Servicio>(HttpMethod.Put, $"api/servicios/{id}", form);

    // ---------- Turnos ----------
    public Task<Resultado<HorarioAtencion>> HorarioAsync() => EnviarAsync<HorarioAtencion>(HttpMethod.Get, "api/turnos/horario");

    public Task<Resultado<List<DateTime>>> HorariosLibresAsync(int servicioId, DateOnly fecha) =>
        EnviarAsync<List<DateTime>>(HttpMethod.Get, $"api/turnos/disponibles?servicioId={servicioId}&fecha={fecha:yyyy-MM-dd}");

    public Task<Resultado<Turno>> ReservarTurnoAsync(int servicioId, DateTime inicio, string? notas) =>
        EnviarAsync<Turno>(HttpMethod.Post, "api/turnos",
            new { servicioId, inicio = inicio.ToString("yyyy-MM-ddTHH:mm:ss"), notas });

    public Task<Resultado<List<Turno>>> MisTurnosAsync() => EnviarAsync<List<Turno>>(HttpMethod.Get, "api/turnos/mios");

    public Task<Resultado<Turno>> CancelarTurnoAsync(int id) => EnviarAsync<Turno>(HttpMethod.Post, $"api/turnos/{id}/cancelar");

    public Task<Resultado<List<Turno>>> AgendaAsync(DateOnly? fecha) =>
        EnviarAsync<List<Turno>>(HttpMethod.Get, fecha is null ? "api/turnos" : $"api/turnos?fecha={fecha:yyyy-MM-dd}");

    // El admin da un turno: a un cliente con cuenta (usuarioId) o a uno nuevo (nombre y teléfono).
    public Task<Resultado<Turno>> DarTurnoAsync(int servicioId, DateTime inicio, string? notas,
        int? usuarioId, string? nuevoNombre, string? nuevoTelefono, string? nuevoEmail) =>
        EnviarAsync<Turno>(HttpMethod.Post, "api/turnos/admin", new
        {
            servicioId,
            inicio = inicio.ToString("yyyy-MM-ddTHH:mm:ss"),
            notas = string.IsNullOrWhiteSpace(notas) ? null : notas,
            usuarioId,
            nuevoNombre = string.IsNullOrWhiteSpace(nuevoNombre) ? null : nuevoNombre,
            nuevoTelefono = string.IsNullOrWhiteSpace(nuevoTelefono) ? null : nuevoTelefono,
            nuevoEmail = string.IsNullOrWhiteSpace(nuevoEmail) ? null : nuevoEmail,
        });

    public Task<Resultado<Turno>> CambiarEstadoTurnoAsync(int id, string estado) =>
        EnviarAsync<Turno>(HttpMethod.Put, $"api/turnos/{id}/estado", new { estado });

    // ---------- Pedidos ----------
    public Task<Resultado<OpcionesTienda>> OpcionesTiendaAsync() =>
        EnviarAsync<OpcionesTienda>(HttpMethod.Get, "api/pedidos/opciones");

    public Task<Resultado<Pedido>> CrearPedidoAsync(IEnumerable<ItemCarrito> items, string entrega, string metodoPago, string? direccion) =>
        EnviarAsync<Pedido>(HttpMethod.Post, "api/pedidos", new
        {
            items = items.Select(i => new { productoId = i.ProductoId, cantidad = i.Cantidad }),
            entrega,
            metodoPago,
            direccionEnvio = direccion,
        });

    public Task<Resultado<List<Pedido>>> MisPedidosAsync() => EnviarAsync<List<Pedido>>(HttpMethod.Get, "api/pedidos/mios");

    public Task<Resultado<Pedido>> CancelarPedidoAsync(int id) => EnviarAsync<Pedido>(HttpMethod.Post, $"api/pedidos/{id}/cancelar");

    public Task<Resultado<List<Pedido>>> TodosLosPedidosAsync(string? estado) =>
        EnviarAsync<List<Pedido>>(HttpMethod.Get, string.IsNullOrEmpty(estado) ? "api/pedidos" : $"api/pedidos?estado={estado}");

    public Task<Resultado<Pedido>> CambiarEstadoPedidoAsync(int id, string estado) =>
        EnviarAsync<Pedido>(HttpMethod.Put, $"api/pedidos/{id}/estado", new { estado });

    // ---------- Pagos con Mercado Pago ----------
    public Task<Resultado<LinkPago>> LinkMercadoPagoAsync(int pedidoId) =>
        EnviarAsync<LinkPago>(HttpMethod.Post, $"api/pedidos/{pedidoId}/mercadopago");

    public Task<Resultado<ResultadoPago>> ConfirmarPagoAsync(string pagoId) =>
        EnviarAsync<ResultadoPago>(HttpMethod.Post, "api/pedidos/confirmar-pago", new { pagoId });

    // ---------- Configuración de la tienda (admin) ----------
    public Task<Resultado<ConfigTienda>> ConfigTiendaAsync() => EnviarAsync<ConfigTienda>(HttpMethod.Get, "api/tienda/config");

    public Task<Resultado<ConfigTienda>> GuardarConfigTiendaAsync(ConfigTiendaForm form) =>
        EnviarAsync<ConfigTienda>(HttpMethod.Put, "api/tienda/config", form);

    // ---------- Lo que hace cada llamada ----------
    private async Task<Resultado<T>> EnviarAsync<T>(HttpMethod metodo, string url, object? cuerpo = null)
    {
        try
        {
            using var pedido = new HttpRequestMessage(metodo, url);
            if (sesion.Token is not null)
                pedido.Headers.Authorization = new AuthenticationHeaderValue("Bearer", sesion.Token);
            if (cuerpo is not null)
                pedido.Content = JsonContent.Create(cuerpo);

            using var respuesta = await http.SendAsync(pedido);

            if (respuesta.IsSuccessStatusCode)
                return new(await respuesta.Content.ReadFromJsonAsync<T>(), null);

            if (respuesta.StatusCode == HttpStatusCode.Unauthorized && sesion.Token is not null)
            {
                await sesion.CerrarAsync();
                return new(default, "Tu sesión venció. Volvé a ingresar.");
            }
            if (respuesta.StatusCode == HttpStatusCode.Forbidden)
                return new(default, "No tenés permiso para hacer esto.");

            return new(default, await LeerErrorAsync(respuesta));
        }
        catch (HttpRequestException)
        {
            return new(default, "No se pudo conectar con el servidor. Revisá que la API esté encendida.");
        }
        catch (TaskCanceledException)
        {
            return new(default, "El servidor tardó demasiado en responder. Probá de nuevo.");
        }
    }

    // La API devuelve { "mensaje": "..." } o, si faltan datos, una lista de errores por campo.
    private static async Task<string> LeerErrorAsync(HttpResponseMessage respuesta)
    {
        try
        {
            using var doc = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
            var raiz = doc.RootElement;
            if (raiz.TryGetProperty("mensaje", out var mensaje)) return mensaje.GetString()!;
            if (raiz.TryGetProperty("errors", out var errores))
                return string.Join(" ", errores.EnumerateObject()
                    .SelectMany(e => e.Value.EnumerateArray().Select(v => v.GetString())));
            if (raiz.TryGetProperty("title", out var titulo)) return titulo.GetString()!;
        }
        catch (JsonException) { }
        return $"Ocurrió un error ({(int)respuesta.StatusCode}). Probá de nuevo.";
    }
}
