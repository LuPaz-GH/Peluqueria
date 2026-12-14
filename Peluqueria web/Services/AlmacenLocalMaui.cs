using Peluqueria_web.Shared.Services;

namespace Peluqueria_web.Services;

// En la app de escritorio/celular, la sesión y el carrito se guardan en las preferencias del dispositivo.
public class AlmacenLocalMaui : IAlmacenLocal
{
    public Task<string?> LeerAsync(string clave) =>
        Task.FromResult(Preferences.Default.ContainsKey(clave) ? Preferences.Default.Get<string?>(clave, null) : null);

    public Task GuardarAsync(string clave, string valor)
    {
        Preferences.Default.Set(clave, valor);
        return Task.CompletedTask;
    }

    public Task BorrarAsync(string clave)
    {
        Preferences.Default.Remove(clave);
        return Task.CompletedTask;
    }
}
