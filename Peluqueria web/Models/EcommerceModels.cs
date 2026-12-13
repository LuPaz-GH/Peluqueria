namespace TuProyecto.Models;

public class ProductoPeluqueria
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Categoria { get; set; } = string.Empty; // "Styling", "Cuidado Capilar", "Herramientas", "Servicio"
    public decimal Precio { get; set; }
    public string Icono { get; set; } = "✂️";
    public string Etiqueta { get; set; } = string.Empty;
}

public class ItemCarrito
{
    public ProductoPeluqueria Producto { get; set; } = new();
    public int Cantidad { get; set; }
}