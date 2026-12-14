using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Peluqueria_web.Api.Data;
using Peluqueria_web.Api.Dtos;
using Peluqueria_web.Api.Models;

namespace Peluqueria_web.Api.Controllers;

[ApiController]
[Route("api/productos")]
public class ProductosController(PeluqueriaDbContext db) : ControllerBase
{
    // GET api/productos?categoria=Styling  -> catálogo (cualquiera lo puede ver)
    // Los inactivos solo aparecen si un admin pide ?incluirInactivos=true
    [HttpGet]
    public async Task<List<ProductoDto>> Listar(string? categoria, bool incluirInactivos = false)
    {
        var query = db.Productos.AsQueryable();

        if (!(incluirInactivos && User.IsInRole(nameof(Rol.Admin))))
            query = query.Where(p => p.Activo);

        if (!string.IsNullOrWhiteSpace(categoria) && categoria != "Todo")
            query = query.Where(p => p.Categoria == categoria);

        return await query.OrderBy(p => p.Id).Select(p => ADto(p)).ToListAsync();
    }

    // GET api/productos/categorias
    [HttpGet("categorias")]
    public async Task<List<string>> Categorias() =>
        await db.Productos.Where(p => p.Activo).Select(p => p.Categoria).Distinct().OrderBy(c => c).ToListAsync();

    // GET api/productos/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProductoDto>> Obtener(int id)
    {
        var producto = await db.Productos.FindAsync(id);
        return producto is null ? NotFound() : ADto(producto);
    }

    // POST api/productos  (solo admin)
    [Authorize(Roles = nameof(Rol.Admin))]
    [HttpPost]
    public async Task<ActionResult<ProductoDto>> Crear(GuardarProductoDto dto)
    {
        var producto = new Producto();
        Copiar(dto, producto);
        db.Productos.Add(producto);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(Obtener), new { id = producto.Id }, ADto(producto));
    }

    // PUT api/productos/5  (solo admin)
    [Authorize(Roles = nameof(Rol.Admin))]
    [HttpPut("{id:int}")]
    public async Task<ActionResult<ProductoDto>> Editar(int id, GuardarProductoDto dto)
    {
        var producto = await db.Productos.FindAsync(id);
        if (producto is null) return NotFound();

        Copiar(dto, producto);
        await db.SaveChangesAsync();
        return ADto(producto);
    }

    // DELETE api/productos/5  (solo admin) -> lo desactiva, no lo borra
    [Authorize(Roles = nameof(Rol.Admin))]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Desactivar(int id)
    {
        var producto = await db.Productos.FindAsync(id);
        if (producto is null) return NotFound();

        producto.Activo = false;
        await db.SaveChangesAsync();
        return NoContent();
    }

    private static void Copiar(GuardarProductoDto dto, Producto p)
    {
        p.Nombre = dto.Nombre.Trim();
        p.Categoria = dto.Categoria.Trim();
        p.Tamanio = dto.Tamanio ?? string.Empty;
        p.Precio = dto.Precio;
        p.Etiqueta = dto.Etiqueta ?? string.Empty;
        p.NombreCorto = dto.NombreCorto ?? p.Nombre;
        p.Tono = dto.Tono ?? "sand";
        p.Stock = dto.Stock;
        p.Activo = dto.Activo;
    }

    private static ProductoDto ADto(Producto p) =>
        new(p.Id, p.Nombre, p.Categoria, p.Tamanio, p.Precio, p.Etiqueta, p.NombreCorto, p.Tono, p.Stock, p.Activo);
}
