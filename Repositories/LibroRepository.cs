using Biblioteca_angel.Data;
using Biblioteca_angel.Models;
using Microsoft.Data.Sqlite;

namespace Biblioteca_angel.Repositories;

public sealed class LibroRepository(Database database) : ILibroRepository
{
    public long Crear(Libro libro)
    {
        using var connection = database.GetConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO libros (isbn, titulo, autor, anio, categoria, disponible)
            VALUES ($isbn, $titulo, $autor, $anio, $categoria, $disponible)
            RETURNING id;
            """;
        AgregarParametros(command, libro);
        return (long)(command.ExecuteScalar() ?? throw new InvalidOperationException("No se pudo crear el libro."));
    }

    public IReadOnlyList<Libro> ObtenerTodos()
    {
        using var connection = database.GetConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT id, titulo, autor, isbn, anio, categoria, disponible FROM libros ORDER BY id;";
        using var reader = command.ExecuteReader();
        var libros = new List<Libro>();
        while (reader.Read()) libros.Add(MapearLibro(reader));
        return libros.AsReadOnly();
    }

    public Libro? ObtenerPorId(long id)
    {
        using var connection = database.GetConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT id, titulo, autor, isbn, anio, categoria, disponible FROM libros WHERE id = $id;";
        command.Parameters.AddWithValue("$id", id);
        using var reader = command.ExecuteReader();
        return reader.Read() ? MapearLibro(reader) : null;
    }

    public bool Actualizar(Libro libro)
    {
        using var connection = database.GetConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE libros SET isbn=$isbn, titulo=$titulo, autor=$autor, anio=$anio,
                categoria=$categoria, disponible=$disponible WHERE id=$id;
            """;
        AgregarParametros(command, libro);
        command.Parameters.AddWithValue("$id", libro.Id);
        return command.ExecuteNonQuery() == 1;
    }

    public bool Eliminar(long id)
    {
        using var connection = database.GetConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM libros WHERE id=$id;";
        command.Parameters.AddWithValue("$id", id);
        return command.ExecuteNonQuery() == 1;
    }

    public int ContarTotal()
    {
        using var connection = database.GetConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM libros;";
        return Convert.ToInt32(command.ExecuteScalar());
    }

    private static void AgregarParametros(SqliteCommand command, Libro libro)
    {
        command.Parameters.AddWithValue("$isbn", libro.ISBN);
        command.Parameters.AddWithValue("$titulo", libro.Titulo);
        command.Parameters.AddWithValue("$autor", libro.Autor);
        command.Parameters.AddWithValue("$anio", libro.AnioPublicacion);
        command.Parameters.AddWithValue("$categoria", libro.Categoria);
        command.Parameters.AddWithValue("$disponible", libro.Disponible ? 1 : 0);
    }

    private static Libro MapearLibro(SqliteDataReader reader) => new(reader.GetInt64(0), reader.GetString(1),
        reader.GetString(2), reader.GetString(3), reader.GetInt32(4), reader.GetString(5))
    { Disponible = reader.GetInt32(6) == 1 };
}
