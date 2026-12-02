using Biblioteca_angel.Data;
using Biblioteca_angel.Models;
using Microsoft.Data.Sqlite;

namespace Biblioteca_angel.Repositories;

public sealed class UsuarioRepository(Database database) : IUsuarioRepository
{
    public long Crear(Usuario usuario)
    {
        using var connection = database.GetConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO usuarios (documento, nombre, email, telefono, activo)
            VALUES ($documento, $nombre, $email, $telefono, $activo) RETURNING id;
            """;
        AgregarParametros(command, usuario);
        return (long)(command.ExecuteScalar() ?? throw new InvalidOperationException("No se pudo crear el usuario."));
    }

    public IReadOnlyList<Usuario> ObtenerTodos()
    {
        using var connection = database.GetConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT id, nombre, documento, email, telefono, activo FROM usuarios ORDER BY id;";
        using var reader = command.ExecuteReader();
        var usuarios = new List<Usuario>();
        while (reader.Read()) usuarios.Add(MapearUsuario(reader));
        return usuarios.AsReadOnly();
    }

    public Usuario? ObtenerPorId(long id)
    {
        using var connection = database.GetConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT id, nombre, documento, email, telefono, activo FROM usuarios WHERE id=$id;";
        command.Parameters.AddWithValue("$id", id);
        using var reader = command.ExecuteReader();
        return reader.Read() ? MapearUsuario(reader) : null;
    }

    public bool Actualizar(Usuario usuario)
    {
        using var connection = database.GetConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE usuarios SET documento=$documento, nombre=$nombre, email=$email,
                telefono=$telefono, activo=$activo WHERE id=$id;
            """;
        AgregarParametros(command, usuario);
        command.Parameters.AddWithValue("$id", usuario.Id);
        return command.ExecuteNonQuery() == 1;
    }

    public bool Eliminar(long id)
    {
        using var connection = database.GetConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM usuarios WHERE id=$id;";
        command.Parameters.AddWithValue("$id", id);
        return command.ExecuteNonQuery() == 1;
    }

    public int ContarTotal()
    {
        using var connection = database.GetConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM usuarios;";
        return Convert.ToInt32(command.ExecuteScalar());
    }

    private static void AgregarParametros(SqliteCommand command, Usuario usuario)
    {
        command.Parameters.AddWithValue("$documento", usuario.Documento);
        command.Parameters.AddWithValue("$nombre", usuario.Nombre);
        command.Parameters.AddWithValue("$email", usuario.Email);
        command.Parameters.AddWithValue("$telefono", usuario.Telefono);
        command.Parameters.AddWithValue("$activo", usuario.Activo ? 1 : 0);
    }

    private static Usuario MapearUsuario(SqliteDataReader reader) => new(reader.GetInt64(0), reader.GetString(1),
        reader.GetString(2), reader.GetString(3), reader.GetString(4)) { Activo = reader.GetInt32(5) == 1 };
}
