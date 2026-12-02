using System.Globalization;
using Biblioteca_angel.Data;
using Biblioteca_angel.Models;
using Microsoft.Data.Sqlite;

namespace Biblioteca_angel.Repositories;

public sealed class PrestamoRepository(Database database) : IPrestamoRepository
{
    public long Crear(Prestamo prestamo)
    {
        using var connection = database.GetConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO prestamos (libro_id, usuario_id, fecha_prestamo, fecha_limite, fecha_devolucion, estado)
            VALUES ($libro, $usuario, $fecha, $limite, $devolucion, $estado) RETURNING id;
            """;
        AgregarParametros(command, prestamo);
        return (long)(command.ExecuteScalar() ?? throw new InvalidOperationException("No se pudo crear el préstamo."));
    }

    public IReadOnlyList<Prestamo> ObtenerTodos()
    {
        using var connection = database.GetConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, libro_id, usuario_id, fecha_prestamo, fecha_limite, fecha_devolucion, estado
            FROM prestamos ORDER BY fecha_limite, id;
            """;
        using var reader = command.ExecuteReader();
        var prestamos = new List<Prestamo>();
        while (reader.Read()) prestamos.Add(MapearPrestamo(reader));
        return prestamos.AsReadOnly();
    }

    public Prestamo? ObtenerPorId(long id)
    {
        using var connection = database.GetConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, libro_id, usuario_id, fecha_prestamo, fecha_limite, fecha_devolucion, estado
            FROM prestamos WHERE id=$id;
            """;
        command.Parameters.AddWithValue("$id", id);
        using var reader = command.ExecuteReader();
        return reader.Read() ? MapearPrestamo(reader) : null;
    }

    public bool Actualizar(Prestamo prestamo)
    {
        using var connection = database.GetConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE prestamos SET libro_id=$libro, usuario_id=$usuario, fecha_prestamo=$fecha,
                fecha_limite=$limite, fecha_devolucion=$devolucion, estado=$estado WHERE id=$id;
            """;
        AgregarParametros(command, prestamo);
        command.Parameters.AddWithValue("$id", prestamo.Id);
        return command.ExecuteNonQuery() == 1;
    }

    public bool Eliminar(long id)
    {
        using var connection = database.GetConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM prestamos WHERE id=$id;";
        command.Parameters.AddWithValue("$id", id);
        return command.ExecuteNonQuery() == 1;
    }

    public long RegistrarPrestamo(Prestamo prestamo)
    {
        using var connection = database.GetConnection();
        using var transaction = connection.BeginTransaction();
        try
        {
            using (var update = connection.CreateCommand())
            {
                update.Transaction = transaction;
                update.CommandText = "UPDATE libros SET disponible=0 WHERE id=$libro AND disponible=1;";
                update.Parameters.AddWithValue("$libro", prestamo.LibroId);
                if (update.ExecuteNonQuery() != 1)
                    throw new InvalidOperationException("El libro no existe o no está disponible para préstamo.");
            }

            using var insert = connection.CreateCommand();
            insert.Transaction = transaction;
            insert.CommandText = """
                INSERT INTO prestamos (libro_id, usuario_id, fecha_prestamo, fecha_limite, fecha_devolucion, estado)
                VALUES ($libro, $usuario, $fecha, $limite, NULL, 'Activo') RETURNING id;
                """;
            insert.Parameters.AddWithValue("$libro", prestamo.LibroId);
            insert.Parameters.AddWithValue("$usuario", prestamo.UsuarioId);
            insert.Parameters.AddWithValue("$fecha", FormatearFecha(prestamo.FechaPrestamo));
            insert.Parameters.AddWithValue("$limite", FormatearFecha(prestamo.FechaLimite));
            long id = (long)(insert.ExecuteScalar() ?? throw new InvalidOperationException("No se pudo registrar el préstamo."));
            transaction.Commit();
            return id;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public bool RegistrarDevolucion(long id, DateTime fechaDevolucion)
    {
        using var connection = database.GetConnection();
        using var transaction = connection.BeginTransaction();
        try
        {
            long? libroId;
            using (var find = connection.CreateCommand())
            {
                find.Transaction = transaction;
                find.CommandText = "SELECT libro_id FROM prestamos WHERE id=$id AND fecha_devolucion IS NULL;";
                find.Parameters.AddWithValue("$id", id);
                object? result = find.ExecuteScalar();
                libroId = result is null || result is DBNull ? null : Convert.ToInt64(result, CultureInfo.InvariantCulture);
            }
            if (libroId is null)
            {
                transaction.Rollback();
                return false;
            }

            using (var updateLoan = connection.CreateCommand())
            {
                updateLoan.Transaction = transaction;
                updateLoan.CommandText = "UPDATE prestamos SET fecha_devolucion=$fecha, estado='Devuelto' WHERE id=$id;";
                updateLoan.Parameters.AddWithValue("$fecha", FormatearFecha(fechaDevolucion));
                updateLoan.Parameters.AddWithValue("$id", id);
                updateLoan.ExecuteNonQuery();
            }
            using (var updateBook = connection.CreateCommand())
            {
                updateBook.Transaction = transaction;
                updateBook.CommandText = "UPDATE libros SET disponible=1 WHERE id=$id;";
                updateBook.Parameters.AddWithValue("$id", libroId.Value);
                updateBook.ExecuteNonQuery();
            }
            transaction.Commit();
            return true;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public int ContarTotal()
    {
        using var connection = database.GetConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM prestamos;";
        return Convert.ToInt32(command.ExecuteScalar());
    }

    private static void AgregarParametros(SqliteCommand command, Prestamo prestamo)
    {
        command.Parameters.AddWithValue("$libro", prestamo.LibroId);
        command.Parameters.AddWithValue("$usuario", prestamo.UsuarioId);
        command.Parameters.AddWithValue("$fecha", FormatearFecha(prestamo.FechaPrestamo));
        command.Parameters.AddWithValue("$limite", FormatearFecha(prestamo.FechaLimite));
        command.Parameters.AddWithValue("$devolucion", prestamo.FechaDevolucion.HasValue ? FormatearFecha(prestamo.FechaDevolucion.Value) : DBNull.Value);
        command.Parameters.AddWithValue("$estado", prestamo.Estado.ToString());
    }

    private static Prestamo MapearPrestamo(SqliteDataReader reader)
    {
        var prestamo = new Prestamo(reader.GetInt64(0), reader.GetInt64(1), reader.GetInt64(2), LeerFecha(reader.GetString(3)))
        {
            FechaLimite = LeerFecha(reader.GetString(4)),
            FechaDevolucion = reader.IsDBNull(5) ? null : LeerFecha(reader.GetString(5))
        };
        if (prestamo.FechaDevolucion.HasValue) prestamo.Estado = EstadoPrestamo.Devuelto;
        else if (reader.GetString(6) == nameof(EstadoPrestamo.Vencido)) prestamo.Estado = EstadoPrestamo.Vencido;
        return prestamo;
    }

    private static string FormatearFecha(DateTime fecha) => fecha.ToString("O", CultureInfo.InvariantCulture);
    private static DateTime LeerFecha(string fecha) => DateTime.Parse(fecha, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
}
