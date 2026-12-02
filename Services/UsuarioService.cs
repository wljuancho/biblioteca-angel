using Biblioteca_angel.Models;
using Biblioteca_angel.Repositories;
using Microsoft.Data.Sqlite;

namespace Biblioteca_angel.Services;

public sealed class UsuarioService(IUsuarioRepository repositorio)
{
    public long AgregarUsuario(Usuario usuario)
    {
        ValidarUsuario(usuario);
        try
        {
            usuario.Id = repositorio.Crear(usuario);
            return usuario.Id;
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
        {
            throw new InvalidOperationException("No se pudo registrar el usuario: el documento ya existe o los datos no cumplen las reglas de la base de datos.", ex);
        }
    }

    public bool ActualizarUsuario(Usuario usuario)
    {
        ValidarUsuario(usuario);
        try { return repositorio.Actualizar(usuario); }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
        {
            throw new InvalidOperationException("No se pudo actualizar el usuario: el documento ya está registrado o los datos no son válidos.", ex);
        }
    }

    public bool EliminarUsuario(long id)
    {
        try { return repositorio.Eliminar(id); }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
        {
            throw new InvalidOperationException("No se puede eliminar el usuario porque tiene préstamos asociados.", ex);
        }
    }

    public IReadOnlyList<Usuario> ObtenerTodos() => repositorio.ObtenerTodos();
    public Usuario? BuscarPorId(long id) => repositorio.ObtenerPorId(id);
    public Usuario? BuscarPorDocumento(string documento) => ObtenerTodos().FirstOrDefault(x => x.Documento.Equals(documento, StringComparison.OrdinalIgnoreCase));
    public IReadOnlyList<Usuario> BuscarPorNombre(string nombre) => ObtenerTodos().Where(x => x.Nombre.Contains(nombre, StringComparison.OrdinalIgnoreCase)).ToList();
    public IReadOnlyList<Usuario> ObtenerOrdenadosPorNombre() => ObtenerTodos().OrderBy(x => x.Nombre, StringComparer.OrdinalIgnoreCase).ToList();
    public int ObtenerTotalUsuarios() => repositorio.ContarTotal();
    public int ObtenerTotalActivos() => ObtenerTodos().Count(x => x.Activo);
    public int ObtenerTotalInactivos() => ObtenerTodos().Count(x => !x.Activo);

    private static void ValidarUsuario(Usuario usuario)
    {
        ArgumentNullException.ThrowIfNull(usuario);
        if (string.IsNullOrWhiteSpace(usuario.Nombre) || string.IsNullOrWhiteSpace(usuario.Documento))
            throw new ArgumentException("El nombre y el documento del usuario son obligatorios.");
    }
}
