using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Peluqueria_web.Api.Data;
using Peluqueria_web.Api.Dtos;
using Peluqueria_web.Api.Models;
using Peluqueria_web.Api.Services;

namespace Peluqueria_web.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(PeluqueriaDbContext db, TokenService tokens, IPasswordHasher<Usuario> hasher) : ControllerBase
{
    // POST api/auth/registro  -> crea una cuenta de cliente
    [HttpPost("registro")]
    public async Task<ActionResult<LoginRespuestaDto>> Registro(RegistroDto dto)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        var existente = await db.Usuarios.FirstOrDefaultAsync(u => u.Email == email);
        if (existente is not null)
        {
            if (existente.PasswordHash != UsuarioSinEmail.SinClave)
                return Conflict(new { mensaje = "Ya existe una cuenta con ese email." });

            // La cuenta la creó el admin al dar un turno: la persona la activa eligiendo su contraseña
            // y ve los turnos que ya tenía.
            existente.Nombre = dto.Nombre.Trim();
            if (!string.IsNullOrWhiteSpace(dto.Telefono)) existente.Telefono = dto.Telefono;
            existente.PasswordHash = hasher.HashPassword(existente, dto.Password);
            await db.SaveChangesAsync();
            return Respuesta(existente);
        }

        var usuario = new Usuario
        {
            Nombre = dto.Nombre.Trim(),
            Email = email,
            Telefono = dto.Telefono,
            Rol = Rol.Cliente,
        };
        usuario.PasswordHash = hasher.HashPassword(usuario, dto.Password);

        db.Usuarios.Add(usuario);
        await db.SaveChangesAsync();

        return Respuesta(usuario);
    }

    // POST api/auth/login  -> devuelve el token
    [HttpPost("login")]
    public async Task<ActionResult<LoginRespuestaDto>> Login(LoginDto dto)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        var usuario = await db.Usuarios.FirstOrDefaultAsync(u => u.Email == email);

        if (usuario is null || usuario.PasswordHash == UsuarioSinEmail.SinClave ||
            hasher.VerifyHashedPassword(usuario, usuario.PasswordHash, dto.Password) == PasswordVerificationResult.Failed)
            return Unauthorized(new { mensaje = "Email o contraseña incorrectos." });

        return Respuesta(usuario);
    }

    // GET api/auth/yo  -> datos del usuario logueado
    [Authorize]
    [HttpGet("yo")]
    public async Task<ActionResult<UsuarioDto>> Yo()
    {
        var usuario = await db.Usuarios.FindAsync(User.UsuarioId());
        return usuario is null ? NotFound() : ADto(usuario);
    }

    // GET api/auth/usuarios  -> lista de clientes (solo admin)
    [Authorize(Roles = nameof(Rol.Admin))]
    [HttpGet("usuarios")]
    public async Task<List<UsuarioDto>> Usuarios() =>
        (await db.Usuarios.OrderBy(u => u.Nombre).ToListAsync()).Select(ADto).ToList();

    private LoginRespuestaDto Respuesta(Usuario usuario)
    {
        var (token, expira) = tokens.CrearToken(usuario);
        return new LoginRespuestaDto(token, expira, ADto(usuario));
    }

    private static UsuarioDto ADto(Usuario u) => new(u.Id, u.Nombre, UsuarioSinEmail.Mostrar(u.Email) ?? "", u.Telefono, u.Rol.ToString());
}
