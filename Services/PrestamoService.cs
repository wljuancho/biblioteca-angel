using Biblioteca_angel.Models;
using Biblioteca_angel.Repositories;
using Microsoft.Data.Sqlite;

namespace Biblioteca_angel.Services;

public sealed class PrestamoService(IPrestamoRepository repositorio, ILibroRepository libros, IUsuarioRepository usuarios)
{
    public long AgregarPrestamo(Prestamo prestamo)
    {
        ArgumentNullException.ThrowIfNull(prestamo);
        var usuario = usuarios.ObtenerPorId(prestamo.UsuarioId)
            ?? throw new InvalidOperationException("No existe el usuario indicado.");
        if (!usuario.Activo) throw new InvalidOperationException("El usuario está inactivo y no puede solicitar préstamos.");
        var libro = libros.ObtenerPorId(prestamo.LibroId)
            ?? throw new InvalidOperationException("No existe el libro indicado.");
        if (!libro.Disponible) throw new InvalidOperationException("El libro ya está prestado.");
        if (prestamo.FechaLimite <= prestamo.FechaPrestamo)
            throw new ArgumentException("La fecha límite debe ser posterior a la fecha del préstamo.");

        try
        {
            prestamo.Id = repositorio.RegistrarPrestamo(prestamo);
            return prestamo.Id;
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
        {
            throw new InvalidOperationException("No se pudo registrar el préstamo porque el libro o el usuario ya no están disponibles.", ex);
        }
    }

    public bool RegistrarDevolucion(long id, DateTime fechaDevolucion)
    {
        var prestamo = repositorio.ObtenerPorId(id);
        if (prestamo is null || prestamo.FechaDevolucion.HasValue) return false;
        if (fechaDevolucion.Date < prestamo.FechaPrestamo.Date)
            throw new ArgumentException("La fecha de devolución no puede ser anterior a la fecha del préstamo.");
        return repositorio.RegistrarDevolucion(id, fechaDevolucion);
    }

    public bool ActualizarPrestamo(Prestamo prestamo)
    {
        ArgumentNullException.ThrowIfNull(prestamo);
        return repositorio.Actualizar(prestamo);
    }

    public bool EliminarPrestamo(long id)
    {
        var prestamo = repositorio.ObtenerPorId(id);
        if (prestamo is null) return false;
        if (prestamo.Estado != EstadoPrestamo.Devuelto)
            throw new InvalidOperationException("Solo se pueden eliminar préstamos devueltos para mantener disponible el libro asociado.");
        return repositorio.Eliminar(id);
    }
    public IReadOnlyList<Prestamo> ObtenerTodos() => repositorio.ObtenerTodos();
    public Prestamo? BuscarPorId(long id) => repositorio.ObtenerPorId(id);
    public IReadOnlyList<Prestamo> BuscarPorEstado(EstadoPrestamo estado) => ObtenerTodos().Where(x => x.Estado == estado).ToList();
    public IReadOnlyList<Prestamo> ObtenerOrdenadosPorFechaLimite() => ObtenerTodos().OrderBy(x => x.FechaLimite).ToList();
    public int ObtenerTotalPrestamos() => repositorio.ContarTotal();
    public int ObtenerTotalActivos() => BuscarPorEstado(EstadoPrestamo.Activo).Count;
    public int ObtenerTotalVencidos() => BuscarPorEstado(EstadoPrestamo.Vencido).Count;
    public int ObtenerTotalDevueltos() => BuscarPorEstado(EstadoPrestamo.Devuelto).Count;
    public double ObtenerPromedioDiasPrestamo()
    {
        var devueltos = BuscarPorEstado(EstadoPrestamo.Devuelto);
        return devueltos.Count == 0 ? 0 : devueltos.Average(x => x.DiasTranscurridos());
    }
}
