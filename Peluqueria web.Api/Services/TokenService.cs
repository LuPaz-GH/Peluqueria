using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Peluqueria_web.Api.Models;

namespace Peluqueria_web.Api.Services;

// Crea el "token" que recibe el usuario al iniciar sesión.
// La web lo manda en cada pedido para demostrar quién es.
public class TokenService(IConfiguration config)
{
    public (string Token, DateTime Expira) CrearToken(Usuario usuario)
    {
        var expira = DateTime.UtcNow.AddHours(config.GetValue("Jwt:HorasDeValidez", 8));
        var clave = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Key"]!));

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = config["Jwt:Issuer"],
            Audience = config["Jwt:Audience"],
            Expires = expira,
            SigningCredentials = new SigningCredentials(clave, SecurityAlgorithms.HmacSha256),
            Subject = new ClaimsIdentity(
            [
                new Claim("sub", usuario.Id.ToString()),
                new Claim("name", usuario.Nombre),
                new Claim("email", usuario.Email),
                new Claim("role", usuario.Rol.ToString()),
            ]),
        };

        return (new JsonWebTokenHandler().CreateToken(descriptor), expira);
    }
}

public static class ClaimsExtensions
{
    // Devuelve el Id del usuario que hizo el pedido a la API.
    public static int UsuarioId(this ClaimsPrincipal user) => int.Parse(user.FindFirstValue("sub")!);

    public static bool EsAdmin(this ClaimsPrincipal user) => user.IsInRole(nameof(Rol.Admin));
}
