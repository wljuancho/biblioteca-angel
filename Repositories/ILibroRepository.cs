using Biblioteca_angel.Models;

namespace Biblioteca_angel.Repositories;

public interface ILibroRepository
{
    long Crear(Libro libro);
    IReadOnlyList<Libro> ObtenerTodos();
    Libro? ObtenerPorId(long id);
    bool Actualizar(Libro libro);
    bool Eliminar(long id);
    int ContarTotal();
}
