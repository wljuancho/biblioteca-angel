using Biblioteca_angel.Models;
using Biblioteca_angel.Repositories;
using Microsoft.Data.Sqlite;

namespace Biblioteca_angel.Services;

public sealed class LibroService(ILibroRepository repositorio)
{
    public long AgregarLibro(Libro libro)
    {
        ValidarLibro(libro);
        try
        {
            libro.Id = repositorio.Crear(libro);
            return libro.Id;
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
        {
            throw new InvalidOperationException("No se pudo registrar el libro: el ISBN ya existe o los datos no cumplen las reglas de la base de datos.", ex);
        }
    }

    public bool ActualizarLibro(Libro libro)
    {
        ValidarLibro(libro);
        try { return repositorio.Actualizar(libro); }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
        {
            throw new InvalidOperationException("No se pudo actualizar el libro: el ISBN ya está registrado o los datos no son válidos.", ex);
        }
    }

    public bool EliminarLibro(long id)
    {
        try { return repositorio.Eliminar(id); }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
        {
            throw new InvalidOperationException("No se puede eliminar el libro porque tiene préstamos asociados.", ex);
        }
    }

    public IReadOnlyList<Libro> ObtenerTodos() => repositorio.ObtenerTodos();
    public Libro? BuscarPorId(long id) => repositorio.ObtenerPorId(id);
    public Libro? BuscarPorIsbn(string isbn) => ObtenerTodos().FirstOrDefault(x => x.ISBN.Equals(isbn, StringComparison.OrdinalIgnoreCase));
    public IReadOnlyList<Libro> BuscarPorTitulo(string titulo) => ObtenerTodos().Where(x => x.Titulo.Contains(titulo, StringComparison.OrdinalIgnoreCase)).ToList();
    public IReadOnlyList<Libro> BuscarPorAutor(string autor) => ObtenerTodos().Where(x => x.Autor.Contains(autor, StringComparison.OrdinalIgnoreCase)).ToList();
    public IReadOnlyList<Libro> ObtenerOrdenadosPorTitulo() => ObtenerTodos().OrderBy(x => x.Titulo, StringComparer.OrdinalIgnoreCase).ToList();
    public IReadOnlyList<Libro> ObtenerOrdenadosPorAnio() => ObtenerTodos().OrderBy(x => x.AnioPublicacion).ToList();
    public int ObtenerTotalLibros() => repositorio.ContarTotal();
    public int ObtenerTotalDisponibles() => ObtenerTodos().Count(x => x.Disponible);
    public int ObtenerTotalPrestados() => ObtenerTodos().Count(x => !x.Disponible);

    private static void ValidarLibro(Libro libro)
    {
        ArgumentNullException.ThrowIfNull(libro);
        if (string.IsNullOrWhiteSpace(libro.Titulo) || string.IsNullOrWhiteSpace(libro.Autor) ||
            string.IsNullOrWhiteSpace(libro.ISBN) || libro.AnioPublicacion <= 0)
            throw new ArgumentException("Título, autor e ISBN son obligatorios y el año debe ser mayor que cero.");
    }
}
