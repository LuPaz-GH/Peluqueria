using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Peluqueria_web.Api.Models;

namespace Peluqueria_web.Api.Services;

// Configuración de Mercado Pago (appsettings.json, sección "MercadoPago").
public class MercadoPagoOptions
{
    // La clave privada de tu cuenta ("Access Token"). Se saca de
    // https://www.mercadopago.com.ar/developers/panel -> Tus integraciones -> Credenciales.
    // NO la pongas en appsettings.json: usá "dotnet user-secrets" (ver instrucciones).
    public string? AccessToken { get; set; }

    // Dirección de la página web, para que Mercado Pago sepa a dónde devolver al cliente.
    public string UrlWeb { get; set; } = "http://localhost:5135/";

    // Dirección pública de esta API (solo cuando esté publicada en internet),
    // para que Mercado Pago avise los pagos aunque el cliente cierre la ventana.
    public string? UrlPublicaApi { get; set; }

    public string ApiUrl { get; set; } = "https://api.mercadopago.com/";
}

public record PagoMercadoPago(string Estado, string? ReferenciaExterna, decimal Monto);

// Habla con Mercado Pago: crea el link de pago y consulta si un pago se aprobó.
public class MercadoPagoService(HttpClient http, IOptions<MercadoPagoOptions> opciones, ILogger<MercadoPagoService> log)
{
    private MercadoPagoOptions O => opciones.Value;

    public bool Configurado => !string.IsNullOrWhiteSpace(O.AccessToken);

    // Crea el "checkout" de Mercado Pago para un pedido y devuelve el link a donde mandar al cliente.
    public async Task<string?> CrearLinkDePagoAsync(Pedido pedido, string emailCliente)
    {
        var web = O.UrlWeb.TrimEnd('/');
        var retorno = $"{web}/pago/resultado";

        var items = pedido.Items.Select(i => (object)new
        {
            id = i.ProductoId.ToString(),
            title = i.Producto.Nombre,
            quantity = i.Cantidad,
            unit_price = i.PrecioUnitario,
            currency_id = "ARS",
        }).ToList();
        if (pedido.CostoEnvio > 0)
            items.Add(new { id = "envio", title = "Envío a domicilio", quantity = 1, unit_price = pedido.CostoEnvio, currency_id = "ARS" });

        var cuerpo = new Dictionary<string, object?>
        {
            ["items"] = items,
            ["external_reference"] = pedido.Id.ToString(),
            ["payer"] = new { email = emailCliente },
            ["back_urls"] = new { success = retorno, failure = retorno, pending = retorno },
            ["statement_descriptor"] = "ATELIER",
        };
        // Mercado Pago no acepta volver solo a "localhost": en la compu, el cliente toca "Volver al sitio".
        if (!EsLocal(web)) cuerpo["auto_return"] = "approved";
        if (!string.IsNullOrWhiteSpace(O.UrlPublicaApi) && !EsLocal(O.UrlPublicaApi))
            cuerpo["notification_url"] = $"{O.UrlPublicaApi.TrimEnd('/')}/api/pagos/webhook";

        try
        {
            using var pedidoHttp = new HttpRequestMessage(HttpMethod.Post, "checkout/preferences") { Content = JsonContent.Create(cuerpo) };
            pedidoHttp.Headers.Authorization = new AuthenticationHeaderValue("Bearer", O.AccessToken);
            using var respuesta = await http.SendAsync(pedidoHttp);
            var texto = await respuesta.Content.ReadAsStringAsync();
            if (!respuesta.IsSuccessStatusCode)
            {
                log.LogError("Mercado Pago rechazó el pedido {Id}: {Status} {Respuesta}", pedido.Id, (int)respuesta.StatusCode, texto);
                return null;
            }

            using var doc = JsonDocument.Parse(texto);
            var raiz = doc.RootElement;
            // Con credenciales de prueba se usa el link de "sandbox".
            if (O.AccessToken!.StartsWith("TEST-") && raiz.TryGetProperty("sandbox_init_point", out var sandbox) && sandbox.GetString() is { Length: > 0 } s)
                return s;
            return raiz.GetProperty("init_point").GetString();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or KeyNotFoundException)
        {
            log.LogError(ex, "No se pudo crear el link de Mercado Pago para el pedido {Id}", pedido.Id);
            return null;
        }
    }

    // Pregunta a Mercado Pago cómo está un pago. Nunca se confía en lo que dice el navegador.
    public async Task<PagoMercadoPago?> ObtenerPagoAsync(string pagoId)
    {
        if (!Configurado || !long.TryParse(pagoId, out _)) return null;
        try
        {
            using var pedidoHttp = new HttpRequestMessage(HttpMethod.Get, $"v1/payments/{pagoId}");
            pedidoHttp.Headers.Authorization = new AuthenticationHeaderValue("Bearer", O.AccessToken);
            using var respuesta = await http.SendAsync(pedidoHttp);
            if (!respuesta.IsSuccessStatusCode)
            {
                log.LogWarning("Mercado Pago no encontró el pago {PagoId}: {Status}", pagoId, (int)respuesta.StatusCode);
                return null;
            }

            using var doc = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
            var raiz = doc.RootElement;
            return new PagoMercadoPago(
                raiz.GetProperty("status").GetString() ?? "",
                raiz.TryGetProperty("external_reference", out var refe) ? refe.GetString() : null,
                raiz.TryGetProperty("transaction_amount", out var monto) ? monto.GetDecimal() : 0);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or KeyNotFoundException or InvalidOperationException)
        {
            log.LogError(ex, "No se pudo consultar el pago {PagoId}", pagoId);
            return null;
        }
    }

    private static bool EsLocal(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var u) && (u.IsLoopback || u.Host == "localhost");
}
