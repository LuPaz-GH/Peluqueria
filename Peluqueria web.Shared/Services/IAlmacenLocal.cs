namespace Peluqueria_web.Shared.Services;

// Guarda datos chicos en el dispositivo (la sesión y el carrito),
// para que no se pierdan al recargar la página.
// La web y la app de escritorio lo implementan cada una a su manera.
public interface IAlmacenLocal
{
    Task<string?> LeerAsync(string clave);
    Task GuardarAsync(string clave, string valor);
    Task BorrarAsync(string clave);
}
