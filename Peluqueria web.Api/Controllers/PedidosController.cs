using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Peluqueria_web.Api.Data;
using Peluqueria_web.Api.Dtos;
using Peluqueria_web.Api.Models;
using Peluqueria_web.Api.Services;

namespace Peluqueria_web.Api.Controllers;

[ApiController]
[Authorize] // Para todo lo de pedidos hay que estar logueado.
[Route("api/pedidos")]
public class PedidosController(PeluqueriaDbContext db, TiendaConfigService tienda, MercadoPagoService mp) : ControllerBase
{
    // GET api/pedidos/opciones  -> costo de envío, datos para transferir y si se puede pagar con tarjeta (público)
    [AllowAnonymous]
    [HttpGet("opciones")]
    public OpcionesTiendaDto Opciones()
    {
        var c = tienda.Actual;
        return new(c.CostoEnvio, c.EnvioGratisDesde, c.AliasTransferencia, c.TitularCuenta, mp.Configurado);
    }

    // POST api/pedidos/5/mercadopago  -> devuelve el link de Mercado Pago para pagar el pedido
    [HttpPost("{id:int}/mercadopago")]
    public async Task<ActionResult<LinkPagoDto>> LinkMercadoPago(int id)
    {
        if (!mp.Configurado)
            return BadRequest(new { mensaje = "El pago con tarjeta todavía no está disponible. Elegí transferencia." });

        var pedido = await db.Pedidos
            .Include(p => p.Usuario)
            .Include(p => p.Items).ThenInclude(i => i.Producto)
            .FirstOrDefaultAsync(p => p.Id == id);
        if (pedido is null) return NotFound();
        if (pedido.UsuarioId != User.UsuarioId()) return Forbid();
        if (pedido.Estado != EstadoPedido.Pendiente)
            return BadRequest(new { mensaje = "Este pedido ya no está pendiente de pago." });

        if (pedido.MetodoPago != MetodoPago.MercadoPago)
        {
            pedido.MetodoPago = MetodoPago.MercadoPago;
            await db.SaveChangesAsync();
        }

        var url = await mp.CrearLinkDePagoAsync(pedido, pedido.Usuario.Email);
        if (url is null)
            return StatusCode(StatusCodes.Status502BadGateway,
                new { mensaje = "No pudimos conectar con Mercado Pago. Probá de nuevo en unos minutos." });

        return new LinkPagoDto(url);
    }

    // POST api/pedidos/confirmar-pago  -> cuando el cliente vuelve de Mercado Pago
    [HttpPost("confirmar-pago")]
    public async Task<ActionResult<ResultadoPagoDto>> ConfirmarPago(ConfirmarPagoDto dto, [FromServices] PagosService pagos)
    {
        var (pedido, estadoPago) = await pagos.ProcesarAsync(dto.PagoId);
        if (pedido is null)
            return NotFound(new { mensaje = "No encontramos ese pago. Si pagaste, revisá Mi cuenta en unos minutos." });
        if (pedido.UsuarioId != User.UsuarioId() && !User.EsAdmin()) return Forbid();

        return new ResultadoPagoDto(estadoPago ?? "unknown", (await CargarDto(pedido.Id))!);
    }

    // POST api/pedidos  -> confirmar el carrito
    [HttpPost]
    public async Task<ActionResult<PedidoDto>> Crear(CrearPedidoDto dto)
    {
        if (dto.Entrega == TipoEntrega.Envio && string.IsNullOrWhiteSpace(dto.DireccionEnvio))
            return BadRequest(new { mensaje = "Para el envío a domicilio falta la dirección." });
        if (dto.MetodoPago == MetodoPago.Efectivo && dto.Entrega != TipoEntrega.Retiro)
            return BadRequest(new { mensaje = "El pago en efectivo es solo para retiro en el local." });
        if (dto.MetodoPago == MetodoPago.MercadoPago && !mp.Configurado)
            return BadRequest(new { mensaje = "El pago con tarjeta todavía no está disponible. Elegí transferencia." });

        // Si el mismo producto viene dos veces, se suman las cantidades.
        var cantidades = dto.Items
            .GroupBy(i => i.ProductoId)
            .ToDictionary(g => g.Key, g => g.Sum(i => i.Cantidad));

        var productos = await db.Productos
            .Where(p => cantidades.Keys.Contains(p.Id) && p.Activo)
            .ToDictionaryAsync(p => p.Id);

        var pedido = new Pedido
        {
            UsuarioId = User.UsuarioId(),
            Entrega = dto.Entrega,
            MetodoPago = dto.MetodoPago,
            DireccionEnvio = dto.Entrega == TipoEntrega.Envio ? dto.DireccionEnvio!.Trim() : null,
        };

        foreach (var (productoId, cantidad) in cantidades)
        {
            if (!productos.TryGetValue(productoId, out var producto))
                return BadRequest(new { mensaje = $"El producto {productoId} no existe o no está disponible." });
            if (producto.Stock < cantidad)
                return Conflict(new { mensaje = $"No hay stock suficiente de {producto.Nombre} (quedan {producto.Stock})." });

            // El precio lo pone el servidor, nunca se confía en el que manda la web.
            pedido.Items.Add(new PedidoItem
            {
                ProductoId = producto.Id,
                Cantidad = cantidad,
                PrecioUnitario = producto.Precio,
            });
            producto.Stock -= cantidad;
        }

        pedido.Subtotal = pedido.Items.Sum(i => i.PrecioUnitario * i.Cantidad);
        pedido.CostoEnvio = pedido.Entrega == TipoEntrega.Envio ? tienda.CalcularEnvio(pedido.Subtotal) : 0;
        pedido.Total = pedido.Subtotal + pedido.CostoEnvio;
        db.Pedidos.Add(pedido);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(Obtener), new { id = pedido.Id }, await CargarDto(pedido.Id));
    }

    // GET api/pedidos/mios  -> las compras del usuario logueado
    [HttpGet("mios")]
    public async Task<List<PedidoDto>> Mios()
    {
        var id = User.UsuarioId();
        return await Proyectar(db.Pedidos.Where(p => p.UsuarioId == id).OrderByDescending(p => p.Fecha)).ToListAsync();
    }

    // GET api/pedidos?estado=Pendiente  -> todos los pedidos (solo admin)
    [Authorize(Roles = nameof(Rol.Admin))]
    [HttpGet]
    public async Task<List<PedidoDto>> Todos(EstadoPedido? estado)
    {
        var query = db.Pedidos.AsQueryable();
        if (estado is not null) query = query.Where(p => p.Estado == estado);
        return await Proyectar(query.OrderByDescending(p => p.Fecha)).ToListAsync();
    }

    // GET api/pedidos/5  -> el dueño del pedido o un admin
    [HttpGet("{id:int}")]
    public async Task<ActionResult<PedidoDto>> Obtener(int id)
    {
        var pedido = await CargarDto(id);
        if (pedido is null) return NotFound();
        if (pedido.UsuarioId != User.UsuarioId() && !User.EsAdmin()) return Forbid();
        return pedido;
    }

    // POST api/pedidos/5/cancelar  -> solo si todavía está pendiente; devuelve el stock
    [HttpPost("{id:int}/cancelar")]
    public async Task<ActionResult<PedidoDto>> Cancelar(int id)
    {
        var pedido = await db.Pedidos.Include(p => p.Items).ThenInclude(i => i.Producto).FirstOrDefaultAsync(p => p.Id == id);
        if (pedido is null) return NotFound();
        if (pedido.UsuarioId != User.UsuarioId() && !User.EsAdmin()) return Forbid();
        if (pedido.Estado != EstadoPedido.Pendiente)
            return BadRequest(new { mensaje = "Solo se pueden cancelar pedidos pendientes." });

        DevolverStock(pedido);
        pedido.Estado = EstadoPedido.Cancelado;
        await db.SaveChangesAsync();
        return (await CargarDto(id))!;
    }

    // PUT api/pedidos/5/estado  -> Pagado, Enviado, Entregado... (solo admin)
    [Authorize(Roles = nameof(Rol.Admin))]
    [HttpPut("{id:int}/estado")]
    public async Task<ActionResult<PedidoDto>> CambiarEstado(int id, CambiarEstadoPedidoDto dto)
    {
        var pedido = await db.Pedidos.Include(p => p.Items).ThenInclude(i => i.Producto).FirstOrDefaultAsync(p => p.Id == id);
        if (pedido is null) return NotFound();
        if (pedido.Estado == EstadoPedido.Cancelado)
            return BadRequest(new { mensaje = "Un pedido cancelado no se puede reabrir." });

        if (dto.Estado == EstadoPedido.Cancelado) DevolverStock(pedido);
        pedido.Estado = dto.Estado;
        await db.SaveChangesAsync();
        return (await CargarDto(id))!;
    }

    private static void DevolverStock(Pedido pedido)
    {
        foreach (var item in pedido.Items) item.Producto.Stock += item.Cantidad;
    }

    // Primero se filtra sobre la tabla y recién al final se arma el DTO.
    private static IQueryable<PedidoDto> Proyectar(IQueryable<Pedido> query) =>
        query.Select(p => new PedidoDto(
            p.Id, p.UsuarioId, p.Usuario.Nombre, p.Fecha, p.Estado.ToString(),
            p.Entrega.ToString(), p.MetodoPago.ToString(), p.Subtotal, p.CostoEnvio, p.Total, p.DireccionEnvio,
            p.Items.Select(i => new PedidoItemDto(
                i.ProductoId, i.Producto.Nombre, i.Cantidad, i.PrecioUnitario, i.PrecioUnitario * i.Cantidad)).ToList()));

    private Task<PedidoDto?> CargarDto(int id) => Proyectar(db.Pedidos.Where(p => p.Id == id)).FirstOrDefaultAsync();
}
