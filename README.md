# Sistema de Biblioteca — EV10

Aplicación de consola en C# y .NET 10 para administrar libros, usuarios y préstamos. La EV10 reemplaza el almacenamiento temporal en listas por SQLite y el patrón repositorio. Los menús trabajan sobre registros guardados; la aplicación no precarga datos de demostración.

## Ejecutar

Requisitos: .NET 10 SDK. El proyecto incluye `Microsoft.Data.Sqlite` 10.0.15.

```powershell
dotnet build
dotnet run
```

Al iniciar, la aplicación crea el esquema si hace falta. La base predeterminada se guarda en:

```text
%LOCALAPPDATA%\BibliotecaAngel\biblioteca.db
```

Para usar otra ruta (por ejemplo, una base temporal de demostración):

```powershell
dotnet run -- --db ".\biblioteca-prueba.db"
```

El archivo de base de datos se excluye de Git mediante `.gitignore`. Cerrar y ejecutar otra vez la aplicación conserva los registros de la misma ruta.

## Menús

- **Libros:** registrar, listar, buscar por ISBN o título, ordenar por título o año, actualizar, eliminar y consultar totales.
- **Usuarios:** registrar, listar, buscar por documento o nombre, ordenar, actualizar estado y datos, eliminar y consultar totales.
- **Préstamos:** registrar para un libro disponible y un usuario activo, listar, buscar por ID o estado, ordenar por fecha límite, devolver y eliminar únicamente préstamos devueltos.
- **Consultas:** búsquedas, ordenaciones e indicadores sobre la información guardada.
- **Estado SQLite:** muestra la ruta real de la base y los conteos guardados para facilitar la verificación después de reiniciar.
- **Ver registros:** presenta las filas recuperadas desde SQLite.

La fecha límite del préstamo se propone a 14 días y puede modificarse al registrarlo. Un préstamo no devuelto pasa a `Vencido` al superar su fecha límite; al registrarse la devolución queda como `Devuelto`. La devolución actualiza el préstamo y la disponibilidad del libro dentro de una única transacción.

## Estructura

- `Data/Database.cs`: cadena de conexión, apertura de conexiones e inicialización del esquema.
- `Models/`: entidades del dominio.
- `Repositories/`: interfaces e implementaciones SQLite para libros, usuarios y préstamos.
- `Services/`: validaciones, búsquedas, ordenaciones, indicadores y reglas de negocio.
- `Program.cs`: composición de dependencias y menús de consola.

El esquema usa tablas `STRICT`, claves primarias, restricciones `NOT NULL`/`CHECK`, ISBN y documentos únicos, y claves foráneas desde préstamos hacia libros y usuarios. Las consultas usan parámetros; las operaciones de préstamo y devolución que modifican dos tablas usan transacciones. Los errores de validación, duplicados y restricciones se muestran con mensajes controlados.

## Comprobación de persistencia para el video EV10

1. Ejecutar `dotnet build` y luego `dotnet run`.
2. Registrar desde el menú un libro, un usuario y un préstamo válido; anotar sus IDs.
3. Mostrar una búsqueda, una ordenación y los indicadores.
4. Registrar una devolución y verificar que el préstamo aparece devuelto y el libro disponible.
5. Cerrar la aplicación, ejecutarla otra vez y recuperar por ID los mismos registros.
6. Abrir la ruta mostrada por el programa en DB Browser for SQLite e inspeccionar `libros`, `usuarios` y `prestamos`.

Para mostrar vencimiento automático, registrar un préstamo con una fecha límite pasada y sin devolución. El estado debe ser vencido; al devolverlo debe pasar a devuelto y el libro volver a estar disponible.

## Git Flow EV10

Los incrementos se trabajan en ramas `feature/*`, se integran a `develop` mediante merge commits y se conservan como evidencia:

- `feature/sqlite-setup`
- `feature/sqlite-repositories`
- `feature/sqlite-services-and-menus`
- `feature/ev10-documentation`

Las ramas anteriores de EV06–EV08 también se mantienen en el repositorio. La actividad solicita cerrar con `release/1.1.0`, integrar la versión en `main` y `develop`, y crear la etiqueta `v1.1.0`.
