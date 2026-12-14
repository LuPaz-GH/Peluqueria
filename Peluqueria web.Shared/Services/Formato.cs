using System.Globalization;

namespace Peluqueria_web.Shared.Services;

// Para mostrar precios y fechas como se usan en Argentina.
public static class Formato
{
    private static readonly CultureInfo Ar = CultureInfo.GetCultureInfo("es-AR");

    public static string Plata(decimal valor) => valor.ToString("C0", Ar);

    public static string Fecha(DateTime fecha) => fecha.ToString("ddd d/M", Ar);

    public static string FechaLarga(DateTime fecha) => fecha.ToString("dddd d 'de' MMMM", Ar);

    public static string FechaHora(DateTime fecha) => fecha.ToString("ddd d/M · HH:mm", Ar);

    public static string Hora(DateTime fecha) => fecha.ToString("HH:mm", Ar);

    public static string Duracion(int minutos) =>
        minutos < 60 ? $"{minutos} min" : minutos % 60 == 0 ? $"{minutos / 60} h" : $"{minutos / 60} h {minutos % 60} min";

    public static string Entrega(string entrega) => entrega == "Envio" ? "Envío a domicilio" : "Retiro en el local";

    public static string Pago(string metodo) => metodo switch
    {
        "Efectivo" => "Efectivo al retirar",
        "MercadoPago" => "Tarjeta / Mercado Pago",
        _ => "Transferencia",
    };

    public static readonly string[] EstadosPedido = ["Pendiente", "Pagado", "Enviado", "Entregado", "Cancelado"];
    public static readonly string[] EstadosTurno = ["Reservado", "Completado", "Cancelado"];
}
