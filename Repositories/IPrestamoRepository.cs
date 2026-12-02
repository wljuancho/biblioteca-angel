using Biblioteca_angel.Models;

namespace Biblioteca_angel.Repositories;

public interface IPrestamoRepository
{
    long Crear(Prestamo prestamo);
    IReadOnlyList<Prestamo> ObtenerTodos();
    Prestamo? ObtenerPorId(long id);
    bool Actualizar(Prestamo prestamo);
    bool Eliminar(long id);
    long RegistrarPrestamo(Prestamo prestamo);
    bool RegistrarDevolucion(long id, DateTime fechaDevolucion);
    int ContarTotal();
}
