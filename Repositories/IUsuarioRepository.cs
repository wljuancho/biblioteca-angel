using Biblioteca_angel.Models;

namespace Biblioteca_angel.Repositories;

public interface IUsuarioRepository
{
    long Crear(Usuario usuario);
    IReadOnlyList<Usuario> ObtenerTodos();
    Usuario? ObtenerPorId(long id);
    bool Actualizar(Usuario usuario);
    bool Eliminar(long id);
    int ContarTotal();
}
