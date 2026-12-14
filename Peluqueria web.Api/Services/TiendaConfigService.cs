using System.Text.Json;
using Microsoft.Extensions.Options;

namespace Peluqueria_web.Api.Services;

public record ConfigTienda(decimal CostoEnvio, decimal EnvioGratisDesde, string AliasTransferencia, string TitularCuenta);

// Costo de envío y datos de transferencia que el admin puede cambiar desde el panel.
// Se guardan en el archivo tienda-config.json (al lado de la base de datos).
// La primera vez se usan los valores de appsettings.json, sección "Tienda".
public class TiendaConfigService
{
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    private readonly string ruta;
    private readonly Lock candado = new();
    private ConfigTienda actual;

    public TiendaConfigService(IOptions<TiendaOptions> opciones, IWebHostEnvironment env, IConfiguration config, ILogger<TiendaConfigService> log)
    {
        ruta = Path.Combine(env.ContentRootPath, config["Tienda:ArchivoConfig"] ?? "tienda-config.json");
        var o = opciones.Value;
        actual = new ConfigTienda(o.CostoEnvio, o.EnvioGratisDesde, o.AliasTransferencia, o.TitularCuenta);

        if (File.Exists(ruta))
        {
            try { actual = JsonSerializer.Deserialize<ConfigTienda>(File.ReadAllText(ruta)) ?? actual; }
            catch (Exception ex) { log.LogWarning(ex, "No se pudo leer {Ruta}; se usan los valores de appsettings.", ruta); }
        }
    }

    public ConfigTienda Actual
    {
        get { lock (candado) return actual; }
    }

    public void Guardar(ConfigTienda nueva)
    {
        lock (candado)
        {
            File.WriteAllText(ruta, JsonSerializer.Serialize(nueva, Json));
            actual = nueva;
        }
    }

    public decimal CalcularEnvio(decimal subtotal)
    {
        var c = Actual;
        return subtotal >= c.EnvioGratisDesde ? 0 : c.CostoEnvio;
    }
}
