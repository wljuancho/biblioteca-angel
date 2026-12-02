using Microsoft.Data.Sqlite;

namespace Biblioteca_angel.Data;

public sealed class Database
{
    private readonly string _connectionString;

    public string DatabasePath { get; }

    public Database(string? databasePath = null)
    {
        string dataDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "BibliotecaAngel");
        Directory.CreateDirectory(dataDirectory);

        DatabasePath = databasePath ?? Path.Combine(dataDirectory, "biblioteca.db");
        string? directory = Path.GetDirectoryName(DatabasePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var builder = new SqliteConnectionStringBuilder
        {
            DataSource = DatabasePath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            ForeignKeys = true
        };
        _connectionString = builder.ToString();
    }

    public SqliteConnection GetConnection()
    {
        var connection = new SqliteConnection(_connectionString);
        try
        {
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "PRAGMA foreign_keys = ON;";
            command.ExecuteNonQuery();
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    public void Initialize()
    {
        using var connection = GetConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS libros (
                id INTEGER PRIMARY KEY,
                isbn TEXT NOT NULL UNIQUE,
                titulo TEXT NOT NULL CHECK(length(trim(titulo)) > 0),
                autor TEXT NOT NULL,
                anio INTEGER NOT NULL CHECK(anio > 0),
                categoria TEXT NOT NULL DEFAULT '',
                disponible INTEGER NOT NULL DEFAULT 1 CHECK(disponible IN (0, 1))
            ) STRICT;

            CREATE TABLE IF NOT EXISTS usuarios (
                id INTEGER PRIMARY KEY,
                documento TEXT NOT NULL UNIQUE,
                nombre TEXT NOT NULL CHECK(length(trim(nombre)) > 0),
                email TEXT NOT NULL DEFAULT '',
                telefono TEXT NOT NULL DEFAULT '',
                activo INTEGER NOT NULL DEFAULT 1 CHECK(activo IN (0, 1))
            ) STRICT;

            CREATE TABLE IF NOT EXISTS prestamos (
                id INTEGER PRIMARY KEY,
                libro_id INTEGER NOT NULL REFERENCES libros(id) ON UPDATE CASCADE ON DELETE RESTRICT,
                usuario_id INTEGER NOT NULL REFERENCES usuarios(id) ON UPDATE CASCADE ON DELETE RESTRICT,
                fecha_prestamo TEXT NOT NULL,
                fecha_limite TEXT NOT NULL,
                fecha_devolucion TEXT,
                estado TEXT NOT NULL CHECK(estado IN ('Activo', 'Devuelto', 'Vencido'))
            ) STRICT;
            """;
        command.ExecuteNonQuery();
    }
}
