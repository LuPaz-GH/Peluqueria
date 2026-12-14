using System.Text.Json;

namespace Peluqueria_web.Shared.Services;

// Sabe quién inició sesión y guarda su token.
public class SesionService(IAlmacenLocal almacen)
{
    private const string Clave = "sesion";

    public bool Listo { get; private set; }
    public string? Token { get; private set; }
    public Usuario? Usuario { get; private set; }
    public DateTime Expira { get; private set; }

    public bool Logueado => Usuario is not null && Expira > DateTime.UtcNow;
    public bool EsAdmin => Logueado && Usuario!.EsAdmin;

    // Avisa a las pantallas cuando alguien entra o sale.
    public event Action? Cambio;

    // Se llama una sola vez al abrir la página, para recuperar la sesión guardada.
    public async Task InicializarAsync()
    {
        if (Listo) return;
        try
        {
            var json = await almacen.LeerAsync(Clave);
            var guardada = json is null ? null : JsonSerializer.Deserialize<LoginRespuesta>(json);
            if (guardada is not null && guardada.Expira > DateTime.UtcNow) Aplicar(guardada);
        }
        catch
        {
            await almacen.BorrarAsync(Clave);
        }
        Listo = true;
        Cambio?.Invoke();
    }

    public async Task IniciarAsync(LoginRespuesta respuesta)
    {
        Aplicar(respuesta);
        await almacen.GuardarAsync(Clave, JsonSerializer.Serialize(respuesta));
        Cambio?.Invoke();
    }

    public async Task CerrarAsync()
    {
        Token = null;
        Usuario = null;
        Expira = default;
        await almacen.BorrarAsync(Clave);
        Cambio?.Invoke();
    }

    private void Aplicar(LoginRespuesta r)
    {
        Token = r.Token;
        Usuario = r.Usuario;
        Expira = r.Expira.ToUniversalTime();
    }
}
