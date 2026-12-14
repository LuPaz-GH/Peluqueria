using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Peluqueria_web.Api.Data;
using Peluqueria_web.Api.Dtos;
using Peluqueria_web.Api.Models;
using Peluqueria_web.Api.Services;

namespace Peluqueria_web.Api.Controllers;

[ApiController]
[Route("api/turnos")]
public class TurnosController(PeluqueriaDbContext db, IOptions<HorarioOptions> horarioOptions) : ControllerBase
{
    private HorarioOptions Horario => horarioOptions.Value;

    // GET api/turnos/horario  -> días y horario de atención (público)
    [HttpGet("horario")]
    public HorarioDto ObtenerHorario() => new(
        Horario.Apertura.ToString("HH:mm"),
        Horario.Cierre.ToString("HH:mm"),
        Horario.DiasAbiertos.Select(d => (int)d).Order().ToList());

    // GET api/turnos/disponibles?servicioId=1&fecha=2026-12-15
    // Devuelve los horarios libres de ese día para ese servicio. No hace falta estar logueado.
    [HttpGet("disponibles")]
    public async Task<ActionResult<List<DateTime>>> Disponibles(int servicioId, DateOnly fecha)
    {
        var servicio = await db.Servicios.FirstOrDefaultAsync(s => s.Id == servicioId && s.Activo);
        if (servicio is null) return NotFound(new { mensaje = "El servicio no existe." });

        if (!Horario.DiasAbiertos.Contains(fecha.DayOfWeek)) return new List<DateTime>();

        var desde = fecha.ToDateTime(TimeOnly.MinValue);
        var hasta = desde.AddDays(1);
        var turnosDelDia = await db.Turnos
            .Where(t => t.Estado == EstadoTurno.Reservado && t.Inicio < hasta && t.Fin > desde)
            .Select(t => new { t.Inicio, t.Fin })
            .ToListAsync();

        var libres = new List<DateTime>();
        var cierre = fecha.ToDateTime(Horario.Cierre);
        for (var inicio = fecha.ToDateTime(Horario.Apertura);
             inicio.AddMinutes(servicio.DuracionMinutos) <= cierre;
             inicio = inicio.AddMinutes(Horario.IntervaloMinutos))
        {
            var fin = inicio.AddMinutes(servicio.DuracionMinutos);
            var ocupados = turnosDelDia.Count(t => t.Inicio < fin && t.Fin > inicio);
            if (inicio > DateTime.Now && ocupados < Horario.TurnosSimultaneos)
                libres.Add(inicio);
        }
        return libres;
    }

    // POST api/turnos  -> reservar un turno (hay que estar logueado)
    [Authorize]
    [HttpPost]
    public async Task<ActionResult<TurnoDto>> Reservar(CrearTurnoDto dto)
    {
        var (turno, error) = await PrepararTurnoAsync(dto.ServicioId, dto.Inicio, dto.Notas);
        if (error is not null) return error;

        turno!.UsuarioId = User.UsuarioId();
        db.Turnos.Add(turno);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(Obtener), new { id = turno.Id }, await CargarDto(turno.Id));
    }

    // POST api/turnos/admin  -> el admin da un turno a un cliente (por teléfono, en el local...)
    // Puede ser un cliente con cuenta (UsuarioId) o uno nuevo (NuevoNombre + NuevoTelefono).
    [Authorize(Roles = nameof(Rol.Admin))]
    [HttpPost("admin")]
    public async Task<ActionResult<TurnoDto>> DarTurno(DarTurnoDto dto)
    {
        // Primero se revisa el horario, así no se crea un cliente si el turno no se puede dar.
        var (turno, error) = await PrepararTurnoAsync(dto.ServicioId, dto.Inicio, dto.Notas);
        if (error is not null) return error;

        Usuario? cliente;
        if (dto.UsuarioId is int usuarioId)
        {
            cliente = await db.Usuarios.FindAsync(usuarioId);
            if (cliente is null) return BadRequest(new { mensaje = "Ese cliente no existe." });
        }
        else
        {
            if (string.IsNullOrWhiteSpace(dto.NuevoNombre))
                return BadRequest(new { mensaje = "Elegí un cliente de la lista o escribí el nombre del cliente nuevo." });

            var email = dto.NuevoEmail?.Trim().ToLowerInvariant();
            cliente = string.IsNullOrEmpty(email) ? null : await db.Usuarios.FirstOrDefaultAsync(u => u.Email == email);
            if (cliente is null)
            {
                // Cliente sin cuenta: se guarda con nombre y teléfono. Si no dejó email, se le pone uno interno
                // que no se muestra. No puede iniciar sesión hasta que se registre con su email real.
                cliente = new Usuario
                {
                    Nombre = dto.NuevoNombre.Trim(),
                    Telefono = string.IsNullOrWhiteSpace(dto.NuevoTelefono) ? null : dto.NuevoTelefono.Trim(),
                    Email = string.IsNullOrEmpty(email) ? UsuarioSinEmail.Generar() : email,
                    Rol = Rol.Cliente,
                };
                cliente.PasswordHash = UsuarioSinEmail.SinClave;
                db.Usuarios.Add(cliente);
            }
        }

        turno!.Usuario = cliente;
        db.Turnos.Add(turno);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(Obtener), new { id = turno.Id }, await CargarDto(turno.Id));
    }

    // Revisa servicio, horario de atención y que no esté ocupado. Devuelve el turno listo para guardar o el error.
    private async Task<(Turno? Turno, ActionResult? Error)> PrepararTurnoAsync(int servicioId, DateTime inicio, string? notas)
    {
        var servicio = await db.Servicios.FirstOrDefaultAsync(s => s.Id == servicioId && s.Activo);
        if (servicio is null) return (null, BadRequest(new { mensaje = "El servicio no existe." }));

        var fin = inicio.AddMinutes(servicio.DuracionMinutos);
        var error = ValidarHorario(inicio, fin);
        if (error is not null) return (null, BadRequest(new { mensaje = error }));

        var ocupados = await db.Turnos.CountAsync(t =>
            t.Estado == EstadoTurno.Reservado && t.Inicio < fin && t.Fin > inicio);
        if (ocupados >= Horario.TurnosSimultaneos)
            return (null, Conflict(new { mensaje = "Ese horario ya está ocupado. Elegí otro." }));

        return (new Turno { ServicioId = servicio.Id, Inicio = inicio, Fin = fin, Notas = notas }, null);
    }

    // GET api/turnos/mios  -> los turnos del usuario logueado
    [Authorize]
    [HttpGet("mios")]
    public async Task<List<TurnoDto>> Mios()
    {
        var id = User.UsuarioId();
        return await Proyectar(db.Turnos.Where(t => t.UsuarioId == id).OrderByDescending(t => t.Inicio)).ToListAsync();
    }

    // GET api/turnos?fecha=2026-12-15  -> agenda completa (solo admin)
    [Authorize(Roles = nameof(Rol.Admin))]
    [HttpGet]
    public async Task<List<TurnoDto>> Agenda(DateOnly? fecha)
    {
        var query = db.Turnos.AsQueryable();
        if (fecha is not null)
        {
            var desde = fecha.Value.ToDateTime(TimeOnly.MinValue);
            var hasta = desde.AddDays(1);
            query = query.Where(t => t.Inicio >= desde && t.Inicio < hasta);
        }
        return await Proyectar(query.OrderBy(t => t.Inicio)).ToListAsync();
    }

    // GET api/turnos/5  -> el dueño del turno o un admin
    [Authorize]
    [HttpGet("{id:int}")]
    public async Task<ActionResult<TurnoDto>> Obtener(int id)
    {
        var turno = await CargarDto(id);
        if (turno is null) return NotFound();
        if (turno.UsuarioId != User.UsuarioId() && !User.EsAdmin()) return Forbid();
        return turno;
    }

    // POST api/turnos/5/cancelar  -> el cliente cancela su turno
    [Authorize]
    [HttpPost("{id:int}/cancelar")]
    public async Task<ActionResult<TurnoDto>> Cancelar(int id)
    {
        var turno = await db.Turnos.FindAsync(id);
        if (turno is null) return NotFound();
        if (turno.UsuarioId != User.UsuarioId() && !User.EsAdmin()) return Forbid();
        if (turno.Estado != EstadoTurno.Reservado)
            return BadRequest(new { mensaje = "Solo se pueden cancelar turnos reservados." });

        turno.Estado = EstadoTurno.Cancelado;
        await db.SaveChangesAsync();
        return (await CargarDto(id))!;
    }

    // PUT api/turnos/5/estado  -> marcar como completado, etc. (solo admin)
    [Authorize(Roles = nameof(Rol.Admin))]
    [HttpPut("{id:int}/estado")]
    public async Task<ActionResult<TurnoDto>> CambiarEstado(int id, CambiarEstadoTurnoDto dto)
    {
        var turno = await db.Turnos.FindAsync(id);
        if (turno is null) return NotFound();

        turno.Estado = dto.Estado;
        await db.SaveChangesAsync();
        return (await CargarDto(id))!;
    }

    private string? ValidarHorario(DateTime inicio, DateTime fin)
    {
        if (inicio <= DateTime.Now) return "El turno tiene que ser en el futuro.";
        if (!Horario.DiasAbiertos.Contains(inicio.DayOfWeek)) return "Ese día la peluquería está cerrada.";
        if (fin.Date != inicio.Date) return "El turno tiene que terminar el mismo día.";

        var horaInicio = TimeOnly.FromDateTime(inicio);
        var horaFin = TimeOnly.FromDateTime(fin);
        if (horaInicio < Horario.Apertura || horaFin > Horario.Cierre)
            return $"El horario de atención es de {Horario.Apertura:HH\\:mm} a {Horario.Cierre:HH\\:mm}.";

        var minutosDesdeApertura = (horaInicio - Horario.Apertura).TotalMinutes;
        if (inicio.Second != 0 || minutosDesdeApertura % Horario.IntervaloMinutos != 0)
            return $"Los turnos empiezan cada {Horario.IntervaloMinutos} minutos.";

        return null;
    }

    // Primero se filtra sobre la tabla y recién al final se arma el DTO.
    private static IQueryable<TurnoDto> Proyectar(IQueryable<Turno> query) =>
        query.Select(t => new TurnoDto(
            t.Id, t.UsuarioId, t.Usuario.Nombre, t.ServicioId, t.Servicio.Nombre,
            t.Inicio, t.Fin, t.Estado.ToString(), t.Notas, t.Usuario.Telefono));

    private Task<TurnoDto?> CargarDto(int id) => Proyectar(db.Turnos.Where(t => t.Id == id)).FirstOrDefaultAsync();
}
