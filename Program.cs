using System.Globalization;
using Biblioteca_angel.Data;
using Biblioteca_angel.Models;
using Biblioteca_angel.Repositories;
using Biblioteca_angel.Services;

internal static class Program
{
    private static LibroService _libros = null!;
    private static UsuarioService _usuarios = null!;
    private static PrestamoService _prestamos = null!;
    private static Database _database = null!;

    private static void Main(string[] args)
    {
        try
        {
            string? path = LeerArgumento(args, "--db");
            _database = new Database(path);
            _database.Initialize();
            var libroRepository = new LibroRepository(_database);
            var usuarioRepository = new UsuarioRepository(_database);
            var prestamoRepository = new PrestamoRepository(_database);
            _libros = new LibroService(libroRepository);
            _usuarios = new UsuarioService(usuarioRepository);
            _prestamos = new PrestamoService(prestamoRepository, libroRepository, usuarioRepository);

            Console.WriteLine($"Base SQLite lista: {_database.DatabasePath}");
            MenuPrincipal();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"No se pudo iniciar la aplicación: {ex.Message}");
        }
    }

    private static string? LeerArgumento(string[] args, string nombre)
    {
        int indice = Array.IndexOf(args, nombre);
        return indice >= 0 && indice + 1 < args.Length ? args[indice + 1] : null;
    }

    private static void MenuPrincipal()
    {
        bool salir = false;
        while (!salir)
        {
            Console.WriteLine("\n========= SISTEMA DE BIBLIOTECA =========");
            Console.WriteLine("1. Libros (CRUD persistente)");
            Console.WriteLine("2. Usuarios (CRUD persistente)");
            Console.WriteLine("3. Préstamos y devoluciones");
            Console.WriteLine("4. Búsquedas, orden y estadísticas");
            Console.WriteLine("5. Estado de la persistencia SQLite");
            Console.WriteLine("6. Salir");
            Console.WriteLine("7. Ver registros guardados");
            Console.WriteLine("8. Consultas y estadísticas sobre datos persistidos");
            Console.Write("Seleccione una opción: ");
            switch (Console.ReadLine()?.Trim())
            {
                case "1": MenuLibros(); break;
                case "2": MenuUsuarios(); break;
                case "3": MenuPrestamos(); break;
                case "4": MenuConsultas(); break;
                case "5": MostrarPersistencia(); break;
                case "6": salir = true; Console.WriteLine("Aplicación cerrada. Los datos guardados en SQLite se conservarán."); break;
                case "7": MostrarRegistros(); break;
                case "8": MostrarFuncionesPersistidas(); break;
                default: Console.WriteLine("Opción no válida."); break;
            }
        }
    }

    private static void MenuLibros()
    {
        bool volver = false;
        while (!volver)
        {
            Console.WriteLine("\n--- LIBROS ---");
            Console.WriteLine("1. Registrar  2. Listar  3. Buscar  4. Ordenar  5. Actualizar  6. Eliminar  7. Estadísticas  0. Volver");
            Console.Write("Opción: ");
            switch (Console.ReadLine()?.Trim())
            {
                case "1": Seguro(RegistrarLibro); break;
                case "2": Seguro(() => Imprimir(_libros.ObtenerTodos(), x => $"{x.Id} | {x.Titulo} | {x.Autor} | ISBN {x.ISBN} | {x.AnioPublicacion} | {(x.Disponible ? "Disponible" : "Prestado")}")); break;
                case "3": Seguro(BuscarLibro); break;
                case "4": Seguro(OrdenarLibros); break;
                case "5": Seguro(ActualizarLibro); break;
                case "6": Seguro(EliminarLibro); break;
                case "7": Console.WriteLine($"Total: {_libros.ObtenerTotalLibros()}, disponibles: {_libros.ObtenerTotalDisponibles()}, prestados: {_libros.ObtenerTotalPrestados()}"); break;
                case "0": volver = true; break;
                default: Console.WriteLine("Opción no válida."); break;
            }
        }
    }

    private static void RegistrarLibro()
    {
        var libro = new Libro(0, LeerObligatorio("Título: "), LeerObligatorio("Autor: "), LeerObligatorio("ISBN: "), LeerEntero("Año de publicación: "), LeerObligatorio("Categoría: "));
        long id = _libros.AgregarLibro(libro);
        Console.WriteLine($"Libro guardado en SQLite con ID {id}.");
    }

    private static void BuscarLibro()
    {
        Console.Write("ISBN o parte del título: ");
        string termino = Console.ReadLine()?.Trim() ?? "";
        var exacto = _libros.BuscarPorIsbn(termino);
        if (exacto is not null) Console.WriteLine($"{exacto.Id} | {exacto.Titulo} | ISBN {exacto.ISBN}");
        else Imprimir(_libros.BuscarPorTitulo(termino), x => $"{x.Id} | {x.Titulo} | {x.Autor} | ISBN {x.ISBN}");
    }

    private static void OrdenarLibros()
    {
        Console.Write("Ordenar por título (T) o año (A): ");
        var lista = Console.ReadLine()?.Trim().Equals("A", StringComparison.OrdinalIgnoreCase) == true
            ? _libros.ObtenerOrdenadosPorAnio() : _libros.ObtenerOrdenadosPorTitulo();
        Imprimir(lista, x => $"{x.AnioPublicacion} | {x.Titulo} | {x.Autor}");
    }

    private static void ActualizarLibro()
    {
        long id = LeerLong("ID del libro: ");
        var libro = _libros.BuscarPorId(id);
        if (libro is null) { Console.WriteLine("No existe ese libro."); return; }
        libro.Titulo = LeerConValor("Título", libro.Titulo);
        libro.Autor = LeerConValor("Autor", libro.Autor);
        libro.ISBN = LeerConValor("ISBN", libro.ISBN);
        libro.AnioPublicacion = LeerEnteroConValor("Año", libro.AnioPublicacion);
        libro.Categoria = LeerConValor("Categoría", libro.Categoria);
        Console.WriteLine(_libros.ActualizarLibro(libro) ? "Libro actualizado en SQLite." : "No se encontró el libro.");
    }

    private static void EliminarLibro()
    {
        long id = LeerLong("ID del libro: ");
        Console.WriteLine(_libros.EliminarLibro(id) ? "Libro eliminado de SQLite." : "No existe ese libro.");
    }

    private static void MenuUsuarios()
    {
        bool volver = false;
        while (!volver)
        {
            Console.WriteLine("\n--- USUARIOS ---");
            Console.WriteLine("1. Registrar  2. Listar  3. Buscar  4. Ordenar  5. Actualizar  6. Eliminar  7. Estadísticas  0. Volver");
            Console.Write("Opción: ");
            switch (Console.ReadLine()?.Trim())
            {
                case "1": Seguro(RegistrarUsuario); break;
                case "2": Seguro(() => Imprimir(_usuarios.ObtenerTodos(), x => $"{x.Id} | {x.Nombre} | Documento {x.Documento} | {(x.Activo ? "Activo" : "Inactivo")}")); break;
                case "3": Seguro(BuscarUsuario); break;
                case "4": Imprimir(_usuarios.ObtenerOrdenadosPorNombre(), x => $"{x.Nombre} | ID {x.Id} | Documento {x.Documento}"); break;
                case "5": Seguro(ActualizarUsuario); break;
                case "6": Seguro(EliminarUsuario); break;
                case "7": Console.WriteLine($"Total: {_usuarios.ObtenerTotalUsuarios()}, activos: {_usuarios.ObtenerTotalActivos()}, inactivos: {_usuarios.ObtenerTotalInactivos()}"); break;
                case "0": volver = true; break;
                default: Console.WriteLine("Opción no válida."); break;
            }
        }
    }

    private static void RegistrarUsuario()
    {
        var usuario = new Usuario(0, LeerObligatorio("Nombre: "), LeerObligatorio("Documento: "), LeerOpcional("Correo electrónico: "), LeerOpcional("Teléfono: "));
        long id = _usuarios.AgregarUsuario(usuario);
        Console.WriteLine($"Usuario guardado en SQLite con ID {id}.");
    }

    private static void BuscarUsuario()
    {
        Console.Write("Documento o parte del nombre: ");
        string termino = Console.ReadLine()?.Trim() ?? "";
        var exacto = _usuarios.BuscarPorDocumento(termino);
        if (exacto is not null) Console.WriteLine($"{exacto.Id} | {exacto.Nombre} | Documento {exacto.Documento}");
        else Imprimir(_usuarios.BuscarPorNombre(termino), x => $"{x.Id} | {x.Nombre} | Documento {x.Documento}");
    }

    private static void ActualizarUsuario()
    {
        long id = LeerLong("ID del usuario: ");
        var usuario = _usuarios.BuscarPorId(id);
        if (usuario is null) { Console.WriteLine("No existe ese usuario."); return; }
        usuario.Nombre = LeerConValor("Nombre", usuario.Nombre);
        usuario.Documento = LeerConValor("Documento", usuario.Documento);
        usuario.Email = LeerConValor("Correo electrónico", usuario.Email);
        usuario.Telefono = LeerConValor("Teléfono", usuario.Telefono);
        usuario.Activo = LeerBooleano("¿Usuario activo? (S/N)", usuario.Activo);
        Console.WriteLine(_usuarios.ActualizarUsuario(usuario) ? "Usuario actualizado en SQLite." : "No se encontró el usuario.");
    }

    private static void EliminarUsuario()
    {
        long id = LeerLong("ID del usuario: ");
        Console.WriteLine(_usuarios.EliminarUsuario(id) ? "Usuario eliminado de SQLite." : "No existe ese usuario.");
    }

    private static void MenuPrestamos()
    {
        bool volver = false;
        while (!volver)
        {
            Console.WriteLine("\n--- PRÉSTAMOS ---");
            Console.WriteLine("1. Registrar préstamo  2. Listar  3. Buscar por ID/estado  4. Ordenar por fecha límite  5. Registrar devolución  6. Eliminar  7. Estadísticas  0. Volver");
            Console.Write("Opción: ");
            switch (Console.ReadLine()?.Trim())
            {
                case "1": Seguro(RegistrarPrestamo); break;
                case "2": Seguro(() => Imprimir(_prestamos.ObtenerTodos(), FormatearPrestamo)); break;
                case "3": Seguro(BuscarPrestamo); break;
                case "4": Imprimir(_prestamos.ObtenerOrdenadosPorFechaLimite(), FormatearPrestamo); break;
                case "5": Seguro(RegistrarDevolucion); break;
                case "6": Seguro(EliminarPrestamo); break;
                case "7": MostrarEstadisticasPrestamos(); break;
                case "0": volver = true; break;
                default: Console.WriteLine("Opción no válida."); break;
            }
        }
    }

    private static void RegistrarPrestamo()
    {
        long libroId = LeerLong("ID del libro disponible: ");
        long usuarioId = LeerLong("ID del usuario activo: ");
        DateTime fecha = LeerFechaOpcional("Fecha del préstamo (dd/MM/yyyy; Enter = hoy)", DateTime.Today);
        DateTime fechaLimite = LeerFechaOpcional("Fecha límite (dd/MM/yyyy; Enter = 14 días)", fecha.AddDays(14));
        var prestamo = new Prestamo(0, libroId, usuarioId, fecha) { FechaLimite = fechaLimite };
        long id = _prestamos.AgregarPrestamo(prestamo);
        Console.WriteLine($"Préstamo guardado con ID {id}; el libro quedó marcado como prestado en la misma transacción.");
    }

    private static void BuscarPrestamo()
    {
        Console.Write("ID o estado (Activo/Vencido/Devuelto): ");
        string termino = Console.ReadLine()?.Trim() ?? "";
        if (long.TryParse(termino, out long id))
        {
            var prestamo = _prestamos.BuscarPorId(id);
            if (prestamo is null) Console.WriteLine("No se encontró el préstamo.");
            else Console.WriteLine(FormatearPrestamo(prestamo));
            return;
        }
        if (Enum.TryParse(termino, true, out EstadoPrestamo estado))
            Imprimir(_prestamos.BuscarPorEstado(estado), FormatearPrestamo);
        else Console.WriteLine("Ingrese un ID o un estado válido.");
    }

    private static void RegistrarDevolucion()
    {
        long id = LeerLong("ID del préstamo por devolver: ");
        bool resultado = _prestamos.RegistrarDevolucion(id, DateTime.Today);
        Console.WriteLine(resultado ? "Devolución registrada; el préstamo se cerró y el libro quedó disponible." : "No existe un préstamo activo con ese ID.");
    }

    private static void EliminarPrestamo()
    {
        long id = LeerLong("ID del préstamo: ");
        Console.WriteLine(_prestamos.EliminarPrestamo(id) ? "Préstamo eliminado de SQLite." : "No existe ese préstamo.");
    }

    private static void MostrarEstadisticasPrestamos()
    {
        Console.WriteLine($"Total: {_prestamos.ObtenerTotalPrestamos()}, activos: {_prestamos.ObtenerTotalActivos()}, vencidos: {_prestamos.ObtenerTotalVencidos()}, devueltos: {_prestamos.ObtenerTotalDevueltos()}, promedio de días prestados: {_prestamos.ObtenerPromedioDiasPrestamo():F1}");
    }

    private static void MenuConsultas()
    {
        Console.WriteLine("\n--- CONSULTAS Y ESTADÍSTICAS PERSISTIDAS ---");
        Console.WriteLine($"Libros: total {_libros.ObtenerTotalLibros()}, disponibles {_libros.ObtenerTotalDisponibles()}, prestados {_libros.ObtenerTotalPrestados()}");
        Console.WriteLine($"Usuarios: total {_usuarios.ObtenerTotalUsuarios()}, activos {_usuarios.ObtenerTotalActivos()}, inactivos {_usuarios.ObtenerTotalInactivos()}");
        MostrarEstadisticasPrestamos();
        Console.WriteLine("Búsqueda por ISBN (Enter para omitir): ");
        string isbn = Console.ReadLine()?.Trim() ?? "";
        if (isbn.Length > 0)
        {
            var libro = _libros.BuscarPorIsbn(isbn);
            Console.WriteLine(libro is null ? "Sin resultados." : $"{libro.Id} | {libro.Titulo} | {libro.Autor}");
        }
        Console.WriteLine("Libros ordenados por año:");
        Imprimir(_libros.ObtenerOrdenadosPorAnio(), x => $"{x.AnioPublicacion} | {x.Titulo}");
        Console.WriteLine("Usuarios ordenados por nombre:");
        Imprimir(_usuarios.ObtenerOrdenadosPorNombre(), x => $"{x.Nombre} | {x.Documento}");
        Console.WriteLine("Préstamos ordenados por fecha límite:");
        Imprimir(_prestamos.ObtenerOrdenadosPorFechaLimite(), FormatearPrestamo);
    }

    private static void MostrarPersistencia()
    {
        Console.WriteLine($"Archivo SQLite: {_database.DatabasePath}");
        Console.WriteLine($"Libros guardados: {_libros.ObtenerTotalLibros()}");
        Console.WriteLine($"Usuarios guardados: {_usuarios.ObtenerTotalUsuarios()}");
        Console.WriteLine($"Préstamos guardados: {_prestamos.ObtenerTotalPrestamos()}");
        Console.WriteLine("Cierre y vuelva a ejecutar la aplicación para verificar que estos registros permanecen.");
    }

    private static void MostrarRegistros()
    {
        Console.WriteLine("\nLibros:"); Imprimir(_libros.ObtenerTodos(), x => $"{x.Id} | {x.Titulo} | ISBN {x.ISBN} | {(x.Disponible ? "Disponible" : "Prestado")}");
        Console.WriteLine("Usuarios:"); Imprimir(_usuarios.ObtenerTodos(), x => $"{x.Id} | {x.Nombre} | Documento {x.Documento} | {(x.Activo ? "Activo" : "Inactivo")}");
        Console.WriteLine("Préstamos:"); Imprimir(_prestamos.ObtenerTodos(), FormatearPrestamo);
    }

    private static void MostrarFuncionesPersistidas()
    {
        Console.WriteLine("\n--- SERVICIOS SOBRE DATOS REALES DE SQLITE ---");
        Console.WriteLine($"Libros: {_libros.ObtenerTotalLibros()}, usuarios: {_usuarios.ObtenerTotalUsuarios()}, préstamos: {_prestamos.ObtenerTotalPrestamos()}");
        Console.WriteLine("Libros ordenados por título:");
        Imprimir(_libros.ObtenerOrdenadosPorTitulo(), x => $"{x.Titulo} — {x.Autor}");
        Console.WriteLine("Préstamos ordenados por fecha límite:");
        Imprimir(_prestamos.ObtenerOrdenadosPorFechaLimite(), FormatearPrestamo);
        Console.WriteLine($"Libros disponibles/prestados: {_libros.ObtenerTotalDisponibles()}/{_libros.ObtenerTotalPrestados()}");
        Console.WriteLine($"Usuarios activos/inactivos: {_usuarios.ObtenerTotalActivos()}/{_usuarios.ObtenerTotalInactivos()}");
        MostrarEstadisticasPrestamos();
    }

    private static string FormatearPrestamo(Prestamo x) => $"{x.Id} | Libro {x.LibroId} | Usuario {x.UsuarioId} | Límite {x.FechaLimite:dd/MM/yyyy} | {x.Estado}";

    private static void Imprimir<T>(IEnumerable<T> elementos, Func<T, string> formatear)
    {
        int cantidad = 0;
        foreach (T elemento in elementos) { Console.WriteLine(formatear(elemento)); cantidad++; }
        if (cantidad == 0) Console.WriteLine("No hay registros guardados.");
    }

    private static void Seguro(Action accion)
    {
        try { accion(); }
        catch (Exception ex) { Console.WriteLine($"Operación no realizada: {ex.Message}"); }
    }

    private static string LeerObligatorio(string etiqueta)
    {
        while (true)
        {
            Console.Write(etiqueta);
            string valor = Console.ReadLine()?.Trim() ?? "";
            if (!string.IsNullOrWhiteSpace(valor)) return valor;
            Console.WriteLine("Este campo es obligatorio.");
        }
    }

    private static string LeerOpcional(string etiqueta) { Console.Write(etiqueta); return Console.ReadLine()?.Trim() ?? ""; }
    private static string LeerConValor(string etiqueta, string actual) { Console.Write($"{etiqueta} [{actual}]: "); string? v = Console.ReadLine()?.Trim(); return string.IsNullOrEmpty(v) ? actual : v; }

    private static long LeerLong(string etiqueta)
    {
        while (true) { Console.Write(etiqueta); if (long.TryParse(Console.ReadLine(), out long value) && value > 0) return value; Console.WriteLine("Ingrese un ID numérico mayor que cero."); }
    }

    private static int LeerEntero(string etiqueta)
    {
        while (true) { Console.Write(etiqueta); if (int.TryParse(Console.ReadLine(), out int value) && value > 0) return value; Console.WriteLine("Ingrese un número mayor que cero."); }
    }

    private static int LeerEnteroConValor(string etiqueta, int actual)
    {
        while (true) { Console.Write($"{etiqueta} [{actual}]: "); string? input = Console.ReadLine(); if (string.IsNullOrWhiteSpace(input)) return actual; if (int.TryParse(input, out int value) && value > 0) return value; Console.WriteLine("Ingrese un número mayor que cero."); }
    }

    private static bool LeerBooleano(string etiqueta, bool actual)
    {
        while (true) { Console.Write($"{etiqueta} [{(actual ? "S" : "N")}]: "); string respuesta = Console.ReadLine()?.Trim().ToUpperInvariant() ?? ""; if (respuesta == "") return actual; if (respuesta == "S") return true; if (respuesta == "N") return false; Console.WriteLine("Responda S o N."); }
    }

    private static DateTime LeerFechaOpcional(string etiqueta, DateTime predeterminada)
    {
        while (true)
        {
            Console.Write($"{etiqueta} [{predeterminada:dd/MM/yyyy}]: ");
            string? entrada = Console.ReadLine()?.Trim();
            if (string.IsNullOrWhiteSpace(entrada)) return predeterminada;
            if (DateTime.TryParseExact(entrada, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime fecha)) return fecha;
            Console.WriteLine("Use el formato dd/MM/yyyy.");
        }
    }
}
