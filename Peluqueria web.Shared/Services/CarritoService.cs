using System.Text.Json;

namespace Peluqueria_web.Shared.Services;

public class ItemCarrito
{
    public int ProductoId { get; set; }
    public string Nombre { get; set; } = "";
    public decimal Precio { get; set; }
    public string Tono { get; set; } = "sand";
    public int Stock { get; set; }
    public int Cantidad { get; set; }
    public decimal Subtotal => Precio * Cantidad;
}

// La bolsa de compras. Se guarda en el dispositivo para no perderla al recargar.
public class CarritoService(IAlmacenLocal almacen)
{
    private const string Clave = "carrito";

    public List<ItemCarrito> Items { get; private set; } = [];
    public bool Abierto { get; private set; }

    public int Cantidad => Items.Sum(i => i.Cantidad);
    public decimal Subtotal => Items.Sum(i => i.Subtotal);

    public event Action? Cambio;

    public async Task InicializarAsync()
    {
        try
        {
            var json = await almacen.LeerAsync(Clave);
            if (json is not null) Items = JsonSerializer.Deserialize<List<ItemCarrito>>(json) ?? [];
        }
        catch
        {
            Items = [];
        }
        Cambio?.Invoke();
    }

    public void Abrir() { Abierto = true; Cambio?.Invoke(); }
    public void Cerrar() { Abierto = false; Cambio?.Invoke(); }
    public void AlternarPanel() { Abierto = !Abierto; Cambio?.Invoke(); }

    public int CantidadDe(int productoId) => Items.FirstOrDefault(i => i.ProductoId == productoId)?.Cantidad ?? 0;

    public Task AgregarAsync(Producto producto)
    {
        var item = Items.FirstOrDefault(i => i.ProductoId == producto.Id);
        if (item is null)
        {
            if (producto.Stock < 1) return Task.CompletedTask;
            Items.Add(new ItemCarrito
            {
                ProductoId = producto.Id, Nombre = producto.Nombre, Precio = producto.Precio,
                Tono = producto.Tono, Stock = producto.Stock, Cantidad = 1,
            });
        }
        else if (item.Cantidad < item.Stock)
        {
            item.Cantidad++;
        }
        Abierto = true;
        return GuardarAsync();
    }

    public Task CambiarCantidadAsync(int productoId, int cantidad)
    {
        var item = Items.FirstOrDefault(i => i.ProductoId == productoId);
        if (item is null) return Task.CompletedTask;

        if (cantidad <= 0) Items.Remove(item);
        else item.Cantidad = Math.Min(cantidad, Math.Max(item.Stock, 1));
        return GuardarAsync();
    }

    public Task QuitarAsync(int productoId)
    {
        Items.RemoveAll(i => i.ProductoId == productoId);
        return GuardarAsync();
    }

    public Task VaciarAsync()
    {
        Items.Clear();
        return GuardarAsync();
    }

    // Actualiza precios y stock con los datos nuevos de la API
    // y saca los productos que ya no se venden.
    public Task ActualizarAsync(IEnumerable<Producto> productos)
    {
        var porId = productos.ToDictionary(p => p.Id);
        Items.RemoveAll(i => !porId.TryGetValue(i.ProductoId, out var p) || !p.Activo || p.Stock < 1);
        foreach (var item in Items)
        {
            var p = porId[item.ProductoId];
            item.Nombre = p.Nombre;
            item.Precio = p.Precio;
            item.Stock = p.Stock;
            item.Cantidad = Math.Min(item.Cantidad, p.Stock);
        }
        return GuardarAsync();
    }

    private async Task GuardarAsync()
    {
        Cambio?.Invoke();
        try { await almacen.GuardarAsync(Clave, JsonSerializer.Serialize(Items)); }
        catch { /* si no se puede guardar, el carrito sigue funcionando en memoria */ }
    }
}
