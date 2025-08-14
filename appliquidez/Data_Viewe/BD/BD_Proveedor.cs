using appliquidez.Data_Viewe.A_Rutas;
using appliquidez.Data_Viewe.Model_View;
using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;


namespace appliquidez.Data_Viewe.BD
{
    public class BD_Proveedor
    {

        #region Crecion de la tabla de base de datos del proveedor

        public static void Create_BD_Proveedor()
        {
            string archivoBD = Ruta_DataBase.RutaCompletaBD;

            try
            {
                using (var conexion = new SqliteConnection($"Data Source={archivoBD}"))
                {
                    conexion.Open();

                    // ✅ Activar claves foráneas para que ON DELETE CASCADE funcione
                    using (var pragma = new SqliteCommand("PRAGMA foreign_keys = ON;", conexion))
                    {
                        pragma.ExecuteNonQuery();
                    }

                    string sql = @"
            CREATE TABLE IF NOT EXISTS Proveedores (
                ID INTEGER PRIMARY KEY AUTOINCREMENT,
                Nombre_Proveedor TEXT,
                Num_Celular_Proveedor TEXT,
                Cedula_Proveedor TEXT,
                Correo_Proveedor TEXT,
                Direccion_Proveedor TEXT
            );

            CREATE TABLE IF NOT EXISTS Productos (
                ID INTEGER PRIMARY KEY AUTOINCREMENT,
                Nombre_Producto TEXT,
                ProveedorID INTEGER,
                FOREIGN KEY (ProveedorID) REFERENCES Proveedores(ID) ON DELETE CASCADE
            );
            ";

                    using (var comando = new SqliteCommand(sql, conexion))
                    {
                        comando.ExecuteNonQuery();
                    }
                }
            }
            catch (SqliteException ex)
            {
                Debug.WriteLine("❌ SQLite Error al crear tablas: Create_BD_Proveedor");
                Debug.WriteLine($"   ➤ Código: {ex.SqliteErrorCode}");
                Debug.WriteLine($"   ➤ Mensaje: {ex.Message}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine("❌ Error general al crear base de datos: " + ex.Message);
            }
        }





        #endregion

        #region funciones Data Proveedor

        public static bool EliminarProveedorYProductos(int proveedorId)
        {
            string archivoBD = Ruta_DataBase.RutaCompletaBD;

            if (!File.Exists(archivoBD))
            {
                Debug.WriteLine("❌ La base de datos no existe: " + archivoBD);
                return false;
            }

            try
            {
                using (var conexion = new SqliteConnection($"Data Source={archivoBD}"))
                {
                    conexion.Open();

                    using (var transaccion = conexion.BeginTransaction())
                    {
                        // Eliminar productos relacionados
                        string sqlProductos = "DELETE FROM Productos WHERE ProveedorID = @id";
                        using (var cmdProd = new SqliteCommand(sqlProductos, conexion, transaccion))
                        {
                            cmdProd.Parameters.AddWithValue("@id", proveedorId);
                            cmdProd.ExecuteNonQuery();
                        }

                        // Eliminar proveedor
                        string sqlProveedor = "DELETE FROM Proveedores WHERE ID = @id";
                        using (var cmdProv = new SqliteCommand(sqlProveedor, conexion, transaccion))
                        {
                            cmdProv.Parameters.AddWithValue("@id", proveedorId);
                            int filas = cmdProv.ExecuteNonQuery();

                            if (filas == 0)
                            {
                                transaccion.Rollback();
                                Debug.WriteLine($"⚠ No se encontró proveedor con ID {proveedorId}");
                                return false;
                            }
                        }

                        transaccion.Commit();
                    }
                }

                Debug.WriteLine($"✔ Proveedor {proveedorId} y sus productos eliminados correctamente.");
                return true;
            }
            catch (SqliteException ex)
            {
                Debug.WriteLine("❌ SQLite Error al eliminar proveedor y productos:");
                Debug.WriteLine($"   ➤ Código: {ex.SqliteErrorCode}");
                Debug.WriteLine($"   ➤ Mensaje: {ex.Message}");
                return false;
            }
            catch (Exception ex)
            {
                Debug.WriteLine("❌ Error general al eliminar proveedor y productos: " + ex.Message);
                return false;
            }
        }


        public static int InsertarProveedor(string nombreProveedor,string numCelularProveedor, string cedulaProveedor,string correoProveedor,string direccionProveedor)
        {
            string archivoBD = Ruta_DataBase.RutaCompletaBD;

            if (!File.Exists(archivoBD))
            {
                Debug.WriteLine("❌ La base de datos no existe: " + archivoBD);
                return -1;
            }

            try
            {
                using (var conexion = new SqliteConnection($"Data Source={archivoBD}"))
                {
                    conexion.Open();

                    string sql = @"
INSERT INTO Proveedores (
    Nombre_Proveedor,
    Num_Celular_Proveedor,
    Cedula_Proveedor,
    Correo_Proveedor,
    Direccion_Proveedor
) VALUES (
    @nombreProveedor,
    @numCelularProveedor,
    @cedulaProveedor,
    @correoProveedor,
    @direccionProveedor
);
SELECT last_insert_rowid();
";

                    using (var comando = new SqliteCommand(sql, conexion))
                    {
                        comando.Parameters.AddWithValue("@nombreProveedor", nombreProveedor ?? "");
                        comando.Parameters.AddWithValue("@numCelularProveedor", numCelularProveedor ?? "");
                        comando.Parameters.AddWithValue("@cedulaProveedor", cedulaProveedor ?? "");
                        comando.Parameters.AddWithValue("@correoProveedor", correoProveedor ?? "");
                        comando.Parameters.AddWithValue("@direccionProveedor", direccionProveedor ?? "");

                        long idInsertado = (long)comando.ExecuteScalar();
                        Debug.WriteLine($"✔ Proveedor insertado con ID: {idInsertado}");
                        return (int)idInsertado;
                    }
                }
            }
            catch (SqliteException ex)
            {
                Debug.WriteLine($"❌ SQLite Error al insertar proveedor: InsertarProveedor");
                Debug.WriteLine($"   ➤ Código: {ex.SqliteErrorCode}");
                Debug.WriteLine($"   ➤ Mensaje: {ex.Message}");
                return -1;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ Error general al insertar proveedor: InsertarProveedor");
                Debug.WriteLine($"   ➤ Tipo: {ex.GetType().Name}");
                Debug.WriteLine($"   ➤ Mensaje: {ex.Message}");
                return -1;
            }
        }




        public static void InsertarProducto(string nombreProducto, int proveedorId)
        {
            string archivoBD = Ruta_DataBase.RutaCompletaBD;

            if (!File.Exists(archivoBD))
            {
                Debug.WriteLine("❌ La base de datos no existe: " + archivoBD);
                return;
            }

            try
            {
                using (var conexion = new SqliteConnection($"Data Source={archivoBD}"))
                {
                    conexion.Open();

                    string sql = @"
                INSERT INTO Productos (Nombre_Producto, ProveedorID)
                VALUES (@nombreProducto, @proveedorId);
            ";

                    using (var comando = new SqliteCommand(sql, conexion))
                    {
                        comando.Parameters.AddWithValue("@nombreProducto", nombreProducto);
                        comando.Parameters.AddWithValue("@proveedorId", proveedorId);

                        int filasAfectadas = comando.ExecuteNonQuery();

                        if (filasAfectadas > 0)
                            Debug.WriteLine("✔ Producto insertado correctamente.");
                        else
                            Debug.WriteLine("⚠ No se insertó ningún producto.");
                    }
                }
            }
            catch (SqliteException ex)
            {
                Debug.WriteLine($"❌ SQLite Error al insertar producto: InsertarProducto");
                Debug.WriteLine($"   ➤ Código: {ex.SqliteErrorCode}");
                Debug.WriteLine($"   ➤ Mensaje: {ex.Message}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ Error general al insertar producto: InsertarProducto");
                Debug.WriteLine($"   ➤ Tipo: {ex.GetType().Name}");
                Debug.WriteLine($"   ➤ Mensaje: {ex.Message}");
            }
        }


        #endregion

        #region Recuperar data list

        public static List<Model_View_BD_Proveedor> Extracto_Proveedor()
        {
            string archivoBD = Ruta_DataBase.RutaCompletaBD;
            var resultado = new List<Model_View_BD_Proveedor>();

            if (!File.Exists(archivoBD))
            {
                Debug.WriteLine("❌ La base de datos no existe: " + archivoBD);
                return resultado;
            }

            try
            {
                using (var conexion = new SqliteConnection($"Data Source={archivoBD}"))
                {
                    conexion.Open();

                    string sql = @"
                SELECT p.ID, p.Nombre_Proveedor, p.Num_Celular_Proveedor,
                       p.Cedula_Proveedor, p.Correo_Proveedor, p.Direccion_Proveedor,
                       pr.Nombre_Producto
                FROM Proveedores p
                LEFT JOIN Productos pr ON pr.ProveedorID = p.ID
                ORDER BY p.ID;
            ";

                    using (var comando = new SqliteCommand(sql, conexion))
                    using (var lector = comando.ExecuteReader())
                    {
                        int proveedorActual = -1;
                        Model_View_BD_Proveedor proveedor = null;

                        while (lector.Read())
                        {
                            int idProveedor = lector.GetInt32(0);

                            if (idProveedor != proveedorActual)
                            {
                                proveedorActual = idProveedor;
                                proveedor = new Model_View_BD_Proveedor
                                {
                                    ID = idProveedor,
                                    Nombre_Proveedor = lector.IsDBNull(1) ? "" : lector.GetString(1),
                                    Num_Celular_Proveedor = lector.IsDBNull(2) ? "" : lector.GetString(2),
                                    Cedula_Proveedor = lector.IsDBNull(3) ? "" : lector.GetString(3),
                                    Correo_Proveedor = lector.IsDBNull(4) ? "" : lector.GetString(4),
                                    Direccion_Proveedor = lector.IsDBNull(5) ? "" : lector.GetString(5),
                                    Productos = new List<string>()
                                };
                                resultado.Add(proveedor);
                            }

                            if (!lector.IsDBNull(6)) // nombre del producto
                            {
                                string nombreProducto = lector.GetString(6);
                                proveedor.Productos.Add(nombreProducto);
                            }
                        }
                    }
                }
            }
            catch (SqliteException ex)
            {
                Debug.WriteLine("❌ SQLite Error al extraer datos: Extracto_Proveedor");
                Debug.WriteLine($"   ➤ Código: {ex.SqliteErrorCode}");
                Debug.WriteLine($"   ➤ Mensaje: {ex.Message}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine("❌ Extracto_Proveedor Error general al extraer datos: " + ex.Message);
            }

            return resultado;
        }


        #endregion

        public static bool ActualizarProveedor(int proveedorId,string nombreProveedor,string numCelularProveedor, string cedulaProveedor,string correoProveedor, string direccionProveedor)
        {
            string archivoBD = Ruta_DataBase.RutaCompletaBD;

            if (!File.Exists(archivoBD))
            {
                Debug.WriteLine("❌ La base de datos no existe: " + archivoBD);
                return false;
            }

            try
            {
                using (var conexion = new SqliteConnection($"Data Source={archivoBD}"))
                {
                    conexion.Open();

                    string sql = @"
                UPDATE Proveedores 
                SET Nombre_Proveedor = @nombreProveedor,
                    Num_Celular_Proveedor = @numCelularProveedor,
                    Cedula_Proveedor = @cedulaProveedor,
                    Correo_Proveedor = @correoProveedor,
                    Direccion_Proveedor = @direccionProveedor
                WHERE ID = @id;
            ";

                    using (var comando = new SqliteCommand(sql, conexion))
                    {
                        comando.Parameters.AddWithValue("@nombreProveedor", nombreProveedor ?? "");
                        comando.Parameters.AddWithValue("@numCelularProveedor", numCelularProveedor ?? "");
                        comando.Parameters.AddWithValue("@cedulaProveedor", cedulaProveedor ?? "");
                        comando.Parameters.AddWithValue("@correoProveedor", correoProveedor ?? "");
                        comando.Parameters.AddWithValue("@direccionProveedor", direccionProveedor ?? "");
                        comando.Parameters.AddWithValue("@id", proveedorId);

                        int filas = comando.ExecuteNonQuery();
                        return filas > 0;
                    }
                }
            }
            catch (SqliteException ex)
            {
                Debug.WriteLine($"❌ SQLite Error al actualizar proveedor: {ex.Message}");
                return false;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ Error general al actualizar proveedor: {ex.Message}");
                return false;
            }
        }


       

        public static List<(int ID, string Nombre_Producto)> ObtenerPorProveedor(int proveedorID)
        {
            var productos = new List<(int, string)>();
            string archivoBD = Ruta_DataBase.RutaCompletaBD;

            try
            {
                using (var conexion = new SqliteConnection($"Data Source={archivoBD}"))
                {
                    conexion.Open();

                    string query = @"
                SELECT ID, Nombre_Producto
                FROM Productos
                WHERE ProveedorID = @proveedorID
                ORDER BY Nombre_Producto;";

                    using (var comando = new SqliteCommand(query, conexion))
                    {
                        comando.Parameters.AddWithValue("@proveedorID", proveedorID);

                        using (var lector = comando.ExecuteReader())
                        {
                            while (lector.Read())
                            {
                                productos.Add((lector.GetInt32(0), lector.GetString(1)));
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("❌ Error al obtener productos por proveedor: " + ex.Message);
            }

            return productos;
        }

        public static bool EliminarProductoDeProveedor(int proveedorId, string nombreProducto)
        {
            string archivoBD = Ruta_DataBase.RutaCompletaBD;

            if (!File.Exists(archivoBD))
            {
                Debug.WriteLine("❌ La base de datos no existe: " + archivoBD);
                return false;
            }

            try
            {
                using (var conexion = new SqliteConnection($"Data Source={archivoBD}"))
                {
                    conexion.Open();
                    string sql = "DELETE FROM Productos WHERE ProveedorID = @proveedorId AND Nombre_Producto = @nombre";

                    using (var comando = new SqliteCommand(sql, conexion))
                    {
                        comando.Parameters.AddWithValue("@proveedorId", proveedorId);
                        comando.Parameters.AddWithValue("@nombre", nombreProducto);

                        int filasAfectadas = comando.ExecuteNonQuery();
                        return filasAfectadas > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("❌ Error al eliminar producto: " + ex.Message);
                return false;
            }
        }

        public static bool InsertarProductoParaProveedor(int proveedorId, string nombreProducto)
        {
            string archivoBD = Ruta_DataBase.RutaCompletaBD;

            if (!File.Exists(archivoBD))
            {
                Debug.WriteLine("❌ La base de datos no existe: " + archivoBD);
                return false;
            }

            try
            {
                using (var conexion = new SqliteConnection($"Data Source={archivoBD}"))
                {
                    conexion.Open();

                    // Evitar duplicados
                    string existeQuery = @"
                SELECT COUNT(1) 
                FROM Productos 
                WHERE ProveedorID = @proveedorId 
                  AND Nombre_Producto = @nombre";

                    using (var checkCmd = new SqliteCommand(existeQuery, conexion))
                    {
                        checkCmd.Parameters.AddWithValue("@proveedorId", proveedorId);
                        checkCmd.Parameters.AddWithValue("@nombre", nombreProducto);

                        long existe = (long)checkCmd.ExecuteScalar();
                        if (existe > 0)
                        {
                            Debug.WriteLine($"⚠ Producto '{nombreProducto}' ya existe para el proveedor {proveedorId}");
                            return false;
                        }
                    }

                    // Insertar si no existe
                    string insertSql = @"
                INSERT INTO Productos (ProveedorID, Nombre_Producto) 
                VALUES (@proveedorId, @nombre)";

                    using (var comando = new SqliteCommand(insertSql, conexion))
                    {
                        comando.Parameters.AddWithValue("@proveedorId", proveedorId);
                        comando.Parameters.AddWithValue("@nombre", nombreProducto);

                        int filasAfectadas = comando.ExecuteNonQuery();
                        return filasAfectadas > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("❌ Error al insertar producto: " + ex.Message);
                return false;
            }
        }


    }
}
