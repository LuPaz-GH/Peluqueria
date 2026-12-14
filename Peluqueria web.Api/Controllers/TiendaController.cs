using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Peluqueria_web.Api.Dtos;
using Peluqueria_web.Api.Models;
using Peluqueria_web.Api.Services;

namespace Peluqueria_web.Api.Controllers;

// Configuración de la tienda que cambia el admin: envío y datos de transferencia.
[ApiController]
[Authorize(Roles = nameof(Rol.Admin))]
[Route("api/tienda")]
public class TiendaController(TiendaConfigService tienda, MercadoPagoService mp) : ControllerBase
{
    // GET api/tienda/config
    [HttpGet("config")]
    public ConfigTiendaDto Obtener() => ADto(tienda.Actual);

    // PUT api/tienda/config
    [HttpPut("config")]
    public ConfigTiendaDto Guardar(GuardarConfigTiendaDto dto)
    {
        var nueva = new ConfigTienda(dto.CostoEnvio, dto.EnvioGratisDesde, dto.AliasTransferencia.Trim(), dto.TitularCuenta.Trim());
        tienda.Guardar(nueva);
        return ADto(nueva);
    }

    private ConfigTiendaDto ADto(ConfigTienda c) =>
        new(c.CostoEnvio, c.EnvioGratisDesde, c.AliasTransferencia, c.TitularCuenta, mp.Configurado);
}

// Mercado Pago avisa acá cada vez que cambia un pago (solo funciona con la API publicada en internet).
[ApiController]
[AllowAnonymous]
[Route("api/pagos")]
public class PagosController(PagosService pagos, ILogger<PagosController> log) : ControllerBase
{
    // POST api/pagos/webhook?type=payment&data.id=123
    [HttpPost("webhook")]
    public async Task<IActionResult> Webhook(
        [FromQuery(Name = "data.id")] string? dataId, [FromQuery] string? id,
        [FromQuery] string? type, [FromQuery] string? topic)
    {
        var pagoId = dataId ?? id;
        var tipo = type ?? topic;

        // A veces los datos vienen en el cuerpo en vez de la dirección.
        if (pagoId is null || tipo is null)
        {
            try
            {
                using var doc = await System.Text.Json.JsonDocument.ParseAsync(Request.Body);
                var raiz = doc.RootElement;
                tipo ??= raiz.TryGetProperty("type", out var t) ? t.GetString() : null;
                if (pagoId is null && raiz.TryGetProperty("data", out var data) && data.TryGetProperty("id", out var did))
                    pagoId = did.ValueKind == System.Text.Json.JsonValueKind.Number ? did.GetRawText() : did.GetString();
            }
            catch (System.Text.Json.JsonException) { }
        }

        // No se confía en el aviso: ProcesarAsync le pregunta a Mercado Pago el estado real del pago.
        if (tipo == "payment" && pagoId is not null)
        {
            var (pedido, estado) = await pagos.ProcesarAsync(pagoId);
            log.LogInformation("Aviso de Mercado Pago: pago {PagoId} {Estado}, pedido {Pedido}", pagoId, estado, pedido?.Id);
        }
        return Ok();
    }
}
