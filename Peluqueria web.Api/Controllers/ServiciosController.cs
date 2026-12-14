using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Peluqueria_web.Api.Data;
using Peluqueria_web.Api.Dtos;
using Peluqueria_web.Api.Models;

namespace Peluqueria_web.Api.Controllers;

[ApiController]
[Route("api/servicios")]
public class ServiciosController(PeluqueriaDbContext db) : ControllerBase
{
    // GET api/servicios  -> corte, color, etc. (cualquiera lo puede ver)
    [HttpGet]
    public async Task<List<ServicioDto>> Listar(bool incluirInactivos = false)
    {
        var query = db.Servicios.AsQueryable();
        if (!(incluirInactivos && User.IsInRole(nameof(Rol.Admin))))
            query = query.Where(s => s.Activo);

        return await query.OrderBy(s => s.Id).Select(s => ADto(s)).ToListAsync();
    }

    // GET api/servicios/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ServicioDto>> Obtener(int id)
    {
        var servicio = await db.Servicios.FindAsync(id);
        return servicio is null ? NotFound() : ADto(servicio);
    }

    // POST api/servicios  (solo admin)
    [Authorize(Roles = nameof(Rol.Admin))]
    [HttpPost]
    public async Task<ActionResult<ServicioDto>> Crear(GuardarServicioDto dto)
    {
        var servicio = new Servicio();
        Copiar(dto, servicio);
        db.Servicios.Add(servicio);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(Obtener), new { id = servicio.Id }, ADto(servicio));
    }

    // PUT api/servicios/5  (solo admin)
    [Authorize(Roles = nameof(Rol.Admin))]
    [HttpPut("{id:int}")]
    public async Task<ActionResult<ServicioDto>> Editar(int id, GuardarServicioDto dto)
    {
        var servicio = await db.Servicios.FindAsync(id);
        if (servicio is null) return NotFound();

        Copiar(dto, servicio);
        await db.SaveChangesAsync();
        return ADto(servicio);
    }

    // DELETE api/servicios/5  (solo admin) -> lo desactiva, no lo borra
    [Authorize(Roles = nameof(Rol.Admin))]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Desactivar(int id)
    {
        var servicio = await db.Servicios.FindAsync(id);
        if (servicio is null) return NotFound();

        servicio.Activo = false;
        await db.SaveChangesAsync();
        return NoContent();
    }

    private static void Copiar(GuardarServicioDto dto, Servicio s)
    {
        s.Nombre = dto.Nombre.Trim();
        s.Descripcion = dto.Descripcion ?? string.Empty;
        s.Precio = dto.Precio;
        s.DuracionMinutos = dto.DuracionMinutos;
        s.Activo = dto.Activo;
    }

    private static ServicioDto ADto(Servicio s) => new(s.Id, s.Nombre, s.Descripcion, s.Precio, s.DuracionMinutos, s.Activo);
}
