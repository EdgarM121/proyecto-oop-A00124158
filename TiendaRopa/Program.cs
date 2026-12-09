using System.Globalization;
using Npgsql;

// Conexión a la base de datos
const string connString = "Host=localhost;Port=5432;Database=postgres;Username=postgres;Password=123456";

// Tallas permitidas (igual que el CHECK de la tabla productos)
string[] tallas = { "XS", "S", "M", "L", "XL", "Única" };

await using var conn = new NpgsqlConnection(connString);
try
{
    await conn.OpenAsync();
}
catch (Exception ex)
{
    Console.WriteLine($"No se pudo conectar a PostgreSQL: {ex.Message}");
    return;
}

// Menú de opciones
bool salir = false;
while (!salir)
{
    Console.Clear();
    Console.WriteLine("==============================");
    Console.WriteLine("    SISTEMA TIENDA DE ROPA");
    Console.WriteLine("==============================");
    Console.WriteLine(" 1. Listar productos");
    Console.WriteLine(" 2. Buscar producto por nombre o categoría");
    Console.WriteLine(" 3. Ver ventas (JOIN)");
    Console.WriteLine(" 4. Estadística por categoría");
    Console.WriteLine(" 5. Agregar producto");
    Console.WriteLine(" 6. Actualizar precio y stock de un producto");
    Console.WriteLine(" 7. Eliminar producto");
    Console.WriteLine(" 0. Salir");
    Console.WriteLine("==============================");
    Console.Write("Seleccione una opción: ");

    string? opcion = Console.ReadLine()?.Trim();
    Console.WriteLine();

    try
    {
        switch (opcion)
        {
            case "1": await ListarProductos(); break;
            case "2": await BuscarProducto(); break;
            case "3": await VerVentas(); break;
            case "4": await EstadisticaCategorias(); break;
            case "5": await AgregarProducto(); break;
            case "6": await ActualizarProducto(); break;
            case "7": await EliminarProducto(); break;
            case "0": salir = true; Console.WriteLine("¡Hasta luego!"); break;
            default: Console.WriteLine("Opción inválida."); break;
        }
    }
    catch (PostgresException ex)
    {
        Console.WriteLine($"Error de base de datos: {MensajeError(ex)}");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error inesperado: {ex.Message}");
    }

    if (!salir)
    {
        Console.WriteLine("\nPresione una tecla para continuar...");
        Console.ReadKey();
    }
}


// 1. Listar productos
async Task ListarProductos()
{
    Console.WriteLine($"{"Id",3} {"Producto",-20} {"Talla",-6} {"Color",-8} {"Precio",10} {"Stock",5}");
    await using var cmd = new NpgsqlCommand(
        "SELECT id, nombre, talla, color, precio, stock FROM productos ORDER BY id", conn);
    await using var reader = await cmd.ExecuteReaderAsync();
    while (await reader.ReadAsync())
    {
        Console.WriteLine(
            $"{reader.GetInt32(0),3} {reader.GetString(1),-20} {reader.GetString(2),-6} " +
            $"{reader.GetString(3),-8} {reader.GetDecimal(4),10:N2} {reader.GetInt32(5),5}");
    }
}

// 2. Buscar productos por nombre o categoría
async Task BuscarProducto()
{
    string texto = Pedir("Nombre o categoría: ");
    const string sql = """
        SELECT p.nombre, p.talla, p.color, c.nombre
        FROM productos p
        INNER JOIN categorias c ON c.id = p.categoria_id
        WHERE p.nombre ILIKE @texto OR c.nombre ILIKE @texto
        ORDER BY p.nombre
        """;
    await using var cmd = new NpgsqlCommand(sql, conn);
    cmd.Parameters.AddWithValue("texto", $"%{texto}%");
    await using var reader = await cmd.ExecuteReaderAsync();

    int total = 0;
    while (await reader.ReadAsync())
    {
        Console.WriteLine(
            $"- {reader.GetString(0)} (talla {reader.GetString(1)}, {reader.GetString(2)}) [{reader.GetString(3)}]");
        total++;
    }
    if (total == 0) Console.WriteLine("No se encontraron productos.");
}

// 3. Ventas con JOIN de 3 tablas
async Task VerVentas()
{
    Console.WriteLine($"{"Cliente",-18} {"Producto",-20} {"Cant.",5} {"Total",10} Fecha");
    const string sql = """
        SELECT c.nombre || ' ' || c.apellido AS cliente, p.nombre AS producto,
               v.cantidad, v.cantidad * v.precio_unitario AS total, v.fecha
        FROM ventas v
        INNER JOIN clientes c ON c.id = v.cliente_id
        INNER JOIN productos p ON p.id = v.producto_id
        ORDER BY v.fecha
        """;
    await using var cmd = new NpgsqlCommand(sql, conn);
    await using var reader = await cmd.ExecuteReaderAsync();
    while (await reader.ReadAsync())
    {
        Console.WriteLine(
            $"{reader.GetString(0),-18} {reader.GetString(1),-20} {reader.GetInt32(2),5} " +
            $"{reader.GetDecimal(3),10:N2} {reader.GetDateTime(4):yyyy-MM-dd}");
    }
}

// 4. Estadística: COUNT, AVG y SUM con GROUP BY
async Task EstadisticaCategorias()
{
    Console.WriteLine($"{"Categoría",-15} {"Productos",9} {"Precio prom.",13} {"Stock total",12}");
    const string sql = """
        SELECT c.nombre,
               COUNT(p.id)                          AS total_productos,
               COALESCE(ROUND(AVG(p.precio), 2), 0) AS precio_promedio,
               COALESCE(SUM(p.stock), 0)            AS stock_total
        FROM categorias c
        LEFT JOIN productos p ON p.categoria_id = c.id
        GROUP BY c.nombre
        ORDER BY total_productos DESC, c.nombre
        """;
    await using var cmd = new NpgsqlCommand(sql, conn);
    await using var reader = await cmd.ExecuteReaderAsync();
    while (await reader.ReadAsync())
    {
        Console.WriteLine(
            $"{reader.GetString(0),-15} {reader.GetInt64(1),9} " +
            $"{reader.GetDecimal(2),13:N2} {reader.GetInt64(3),12}");
    }
}

// 5. Agregar producto
async Task AgregarProducto()
{
    await MostrarCategorias();

    string nombre = Pedir("Nombre: ");
    string codigo = Pedir("Código (ej. CAM-003): ").ToUpper();
    string talla = PedirTalla();
    string color = Pedir("Color: ");
    decimal precio = PedirDecimal("Precio: ");
    int stock = PedirEntero("Stock: ");
    int categoriaId = PedirEntero("Id de la categoría: ");

    const string sql = """
        INSERT INTO productos (nombre, codigo, talla, color, precio, stock, categoria_id)
        VALUES (@nombre, @codigo, @talla, @color, @precio, @stock, @cat)
        RETURNING id
        """;
    await using var cmd = new NpgsqlCommand(sql, conn);
    cmd.Parameters.AddWithValue("nombre", nombre);
    cmd.Parameters.AddWithValue("codigo", codigo);
    cmd.Parameters.AddWithValue("talla", talla);
    cmd.Parameters.AddWithValue("color", color);
    cmd.Parameters.AddWithValue("precio", precio);
    cmd.Parameters.AddWithValue("stock", stock);
    cmd.Parameters.AddWithValue("cat", categoriaId);

    var id = await cmd.ExecuteScalarAsync();
    Console.WriteLine($"Producto agregado con id {id}.");
}

// 6. Actualizar precio y stock
async Task ActualizarProducto()
{
    int id = PedirEntero("Id del producto: ");
    decimal precio = PedirDecimal("Nuevo precio: ");
    int stock = PedirEntero("Nuevo stock: ");

    await using var cmd = new NpgsqlCommand(
        "UPDATE productos SET precio = @precio, stock = @stock WHERE id = @id", conn);
    cmd.Parameters.AddWithValue("precio", precio);
    cmd.Parameters.AddWithValue("stock", stock);
    cmd.Parameters.AddWithValue("id", id);

    int filas = await cmd.ExecuteNonQueryAsync();
    Console.WriteLine(filas > 0 ? "Producto actualizado." : "No existe un producto con ese id.");
}

// 7. Eliminar producto con confirmación
async Task EliminarProducto()
{
    int id = PedirEntero("Id del producto a eliminar: ");
    if (Pedir("¿Seguro? (s/n): ").ToLower() != "s")
    {
        Console.WriteLine("Cancelado.");
        return;
    }

    await using var cmd = new NpgsqlCommand("DELETE FROM productos WHERE id = @id", conn);
    cmd.Parameters.AddWithValue("id", id);

    int filas = await cmd.ExecuteNonQueryAsync();
    Console.WriteLine(filas > 0 ? "Producto eliminado." : "No existe un producto con ese id.");
}

// Mostrar categorías disponibles
async Task MostrarCategorias()
{
    Console.WriteLine("Categorías disponibles:");
    await using var cmd = new NpgsqlCommand("SELECT id, nombre FROM categorias ORDER BY id", conn);
    await using var reader = await cmd.ExecuteReaderAsync();
    while (await reader.ReadAsync())
        Console.WriteLine($"  {reader.GetInt32(0)}. {reader.GetString(1)}");
    Console.WriteLine();
}
    
// Traducir errores comunes de PostgreSQL
string MensajeError(PostgresException ex) => ex.SqlState switch
{
    "23505" => "Ya existe un registro con ese valor único (por ejemplo, el código del producto).",
    "23503" => "No se puede completar: hay datos relacionados (categoría inexistente o producto con ventas).",
    "23514" => "Un valor no cumple las reglas permitidas (precio, stock o talla inválidos).",
    "23502" => "Falta un campo obligatorio.",
    _ => ex.MessageText
};

// Leer datos del usuario
string Pedir(string mensaje)
{
    while (true)
    {
        Console.Write(mensaje);
        string? valor = Console.ReadLine()?.Trim();
        if (!string.IsNullOrEmpty(valor)) return valor;
        Console.WriteLine("El valor no puede estar vacío.");
    }
}

int PedirEntero(string mensaje)
{
    while (true)
    {
        if (int.TryParse(Pedir(mensaje), out int numero)) return numero;
        Console.WriteLine("Debe ser un número entero.");
    }
}

decimal PedirDecimal(string mensaje)
{
    while (true)
    {
        string texto = Pedir(mensaje).Replace(',', '.');
        if (decimal.TryParse(texto, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal numero))
            return numero;
        Console.WriteLine("Debe ser un número válido (ej. 250.50).");
    }
}

string PedirTalla()
{
    while (true)
    {
        string valor = Pedir("Talla (XS, S, M, L, XL, Única): ");
        string? talla = tallas.FirstOrDefault(t => t.Equals(valor, StringComparison.OrdinalIgnoreCase));
        if (talla != null) return talla;
        Console.WriteLine("Talla inválida. Use XS, S, M, L, XL o Única.");
    }
}
