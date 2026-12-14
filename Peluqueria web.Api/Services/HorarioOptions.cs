namespace Peluqueria_web.Api.Services;

// Horario de atención. Se configura en appsettings.json, sección "Horario".
public class HorarioOptions
{
    public TimeOnly Apertura { get; set; } = new(9, 0);
    public TimeOnly Cierre { get; set; } = new(19, 0);

    // Empieza vacía a propósito: si tuviera valores, los de appsettings.json se sumarían a estos
    // en vez de reemplazarlos. Si no se configura nada, Program.cs pone martes a sábado.
    public List<DayOfWeek> DiasAbiertos { get; set; } = [];

    public static readonly DayOfWeek[] DiasPorDefecto =
        [DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday];

    // Cada cuántos minutos empieza un turno posible (9:00, 9:30, 10:00...).
    public int IntervaloMinutos { get; set; } = 30;

    // Cuántas personas se pueden atender a la vez (sillones / peluqueras).
    public int TurnosSimultaneos { get; set; } = 1;
}
