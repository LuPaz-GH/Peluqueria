using Peluqueria_web.Api.Data;
using Peluqueria_web.Api.Models;

namespace Peluqueria_web.Api.Services;

// Cuando Mercado Pago avisa de un pago (o el cliente vuelve a la tienda),
// se consulta el pago y, si está aprobado y el monto coincide, el pedido pasa a "Pagado".
public class PagosService(PeluqueriaDbContext db, MercadoPagoService mp, ILogger<PagosService> log)
{
    public async Task<(Pedido? Pedido, string? EstadoPago)> ProcesarAsync(string pagoId)
    {
        var pago = await mp.ObtenerPagoAsync(pagoId);
        if (pago is null) return (null, null);
        if (!int.TryParse(pago.ReferenciaExterna, out var pedidoId)) return (null, pago.Estado);

        var pedido = await db.Pedidos.FindAsync(pedidoId);
        if (pedido is null) return (null, pago.Estado);

        if (pago.Estado == "approved")
        {
            if (pedido.Estado == EstadoPedido.Pendiente && pago.Monto >= pedido.Total - 0.01m)
            {
                pedido.Estado = EstadoPedido.Pagado;
                pedido.MetodoPago = MetodoPago.MercadoPago;
                await db.SaveChangesAsync();
                log.LogInformation("Pedido {Id} pagado con Mercado Pago (pago {PagoId})", pedido.Id, pagoId);
            }
            else if (pedido.Estado == EstadoPedido.Cancelado)
            {
                log.LogWarning("Se aprobó el pago {PagoId} de un pedido cancelado ({Id}): hay que devolver el dinero.", pagoId, pedido.Id);
            }
            else if (pago.Monto < pedido.Total - 0.01m)
            {
                log.LogWarning("El pago {PagoId} ({Monto}) no cubre el total del pedido {Id} ({Total}).", pagoId, pago.Monto, pedido.Id, pedido.Total);
            }
        }
        return (pedido, pago.Estado);
    }
}
