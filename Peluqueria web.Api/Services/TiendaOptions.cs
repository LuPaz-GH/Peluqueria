namespace Peluqueria_web.Api.Services;

// Valores iniciales de envío y datos de pago (appsettings.json, sección "Tienda").
// Después el admin los cambia desde el panel y quedan guardados en tienda-config.json.
public class TiendaOptions
{
    public decimal CostoEnvio { get; set; } = 6500;
    public decimal EnvioGratisDesde { get; set; } = 80000;
    public string AliasTransferencia { get; set; } = "CONFIGURAR.ALIAS";
    public string TitularCuenta { get; set; } = "Configurar titular";
}
