using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Peluqueria_web.Shared.Services;

namespace Peluqueria_web.Web.Services;

// Guarda la sesión y el carrito en el navegador, encriptados.
public class AlmacenLocalWeb(ProtectedLocalStorage storage) : IAlmacenLocal
{
    public async Task<string?> LeerAsync(string clave)
    {
        try
        {
            var resultado = await storage.GetAsync<string>(clave);
            return resultado.Success ? resultado.Value : null;
        }
        catch
        {
            // Si el dato guardado está dañado o es de una versión vieja, se descarta.
            await BorrarAsync(clave);
            return null;
        }
    }

    public async Task GuardarAsync(string clave, string valor) => await storage.SetAsync(clave, valor);

    public async Task BorrarAsync(string clave)
    {
        try { await storage.DeleteAsync(clave); }
        catch { /* el navegador se desconectó: no hay nada que borrar */ }
    }
}
