namespace Biblioteca_angel.Models;

public class Prestamo
{
    public long Id { get; set; }
    public long LibroId { get; set; }
    public long UsuarioId { get; set; }
    public DateTime FechaPrestamo { get; set; }
    public DateTime? FechaDevolucion { get; set; }
    private EstadoPrestamo _estado = EstadoPrestamo.Activo;
    public EstadoPrestamo Estado
    {
        get => FechaDevolucion.HasValue || _estado == EstadoPrestamo.Devuelto
            ? EstadoPrestamo.Devuelto
            : EstaVencido() ? EstadoPrestamo.Vencido : EstadoPrestamo.Activo;
        set => _estado = value;
    }

    public Prestamo()
    {
        FechaPrestamo = DateTime.Now;
        FechaLimite = FechaPrestamo.AddDays(14);
        FechaDevolucion = null;
        Estado = EstadoPrestamo.Activo;
    }

    public Prestamo(long id, long libroId, long usuarioId, DateTime fechaPrestamo)
    {
        Id = id;
        LibroId = libroId;
        UsuarioId = usuarioId;
        FechaPrestamo = fechaPrestamo;
        FechaLimite = fechaPrestamo.AddDays(14);
        FechaDevolucion = null;
        Estado = EstadoPrestamo.Activo;
    }

    public DateTime FechaLimite { get; set; }

    public bool EstaVencido()
    {
        return !FechaDevolucion.HasValue && _estado != EstadoPrestamo.Devuelto && DateTime.Today > FechaLimite.Date;
    }

    public int DiasTranscurridos()
    {
        DateTime fechaFin = FechaDevolucion ?? DateTime.Now;
        return (int)(fechaFin - FechaPrestamo).TotalDays;
    }

    public string ResumenCorto()
    {
        return $"Préstamo {Id}: Libro {LibroId} - Usuario {UsuarioId} - {Estado}";
    }

    public string DetalleCompleto()
    {
        return $"Id: {Id}\nLibro Id: {LibroId}\nUsuario Id: {UsuarioId}\nFecha Préstamo: {FechaPrestamo:dd/MM/yyyy}\nFecha Devolución: {FechaDevolucion?.ToString("dd/MM/yyyy") ?? "Pendiente"}\nEstado: {Estado}";
    }

    public override string ToString()
    {
        return ResumenCorto();
    }
}
