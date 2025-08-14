using appliquidez.Data_Viewe.Model_View;
using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace appliquidez.Data_Viewe.BD
{
    internal class BD_Compra_Proveedor
    {
     
        public static void CreateTablasCompras()
        {
            string archivoBD = A_Rutas.Ruta_DataBase.RutaCompletaBD;

            try
            {
                using (var conexion = new SqliteConnection($"Data Source={archivoBD}"))
                {
                    conexion.Open();

                    string sql = @"
CREATE TABLE IF NOT EXISTS Compra_Proveedor (
    ID INTEGER PRIMARY KEY AUTOINCREMENT,
    Fecha TEXT NOT NULL, -- ISO 8601
    ProveedorID INTEGER NOT NULL,
    FOREIGN KEY (ProveedorID) REFERENCES Proveedores(ID)
);

CREATE TABLE IF NOT EXISTS Compra_Detalle (
    ID INTEGER PRIMARY KEY AUTOINCREMENT,
    CompraID INTEGER NOT NULL,
    ProductoID INTEGER,
    Cantidad INTEGER,
    Cantidad_Medida TEXT,
    PrecioUnitario INTEGER,
    Total_Producto INTEGER,
    Fecha_Producto TEXT, -- nueva columna para la fecha del producto
    FOREIGN KEY (CompraID) REFERENCES Compra_Proveedor(ID),
    FOREIGN KEY (ProductoID) REFERENCES Productos(ID)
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
                Debug.WriteLine("❌ SQLite Error al crear tablas de compras:");
                Debug.WriteLine($"   ➤ Código: {ex.SqliteErrorCode}");
                Debug.WriteLine($"   ➤ Mensaje: {ex.Message}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine("❌ Error general al crear tablas de compras: " + ex.Message);
            }
        }





        public static bool InsertarDatosCompra(int proveedorID, List<(int productoID, int cantidad, string cantidadMedida, decimal precio, DateTime fechaProducto)> productos)
        {
            string rutaBD = A_Rutas.Ruta_DataBase.RutaCompletaBD;

            try
            {
                using var conexion = new SqliteConnection($"Data Source={rutaBD}");
                conexion.Open();

                // Validar que el proveedor existe
                using (var checkProv = new SqliteCommand("SELECT COUNT(*) FROM Proveedores WHERE ID = @id", conexion))
                {
                    checkProv.Parameters.AddWithValue("@id", proveedorID);
                    if ((long)checkProv.ExecuteScalar() == 0)
                    {
                        Debug.WriteLine($"❌ El proveedor con ID {proveedorID} no existe.");
                        return false;
                    }
                }

                // Validar que todos los productos existen y pertenecen al proveedor
                foreach (var item in productos)
                {
                    using var checkProd = new SqliteCommand("SELECT ProveedorID FROM Productos WHERE ID = @id", conexion);
                    checkProd.Parameters.AddWithValue("@id", item.productoID);
                    var result = checkProd.ExecuteScalar();

                    if (result == null || result == DBNull.Value)
                    {
                        Debug.WriteLine($"❌ El producto con ID {item.productoID} no existe.");
                        return false;
                    }

                    int proveedorProducto = Convert.ToInt32(result);
                    if (proveedorProducto != proveedorID)
                    {
                        Debug.WriteLine($"❌ El producto con ID {item.productoID} pertenece al proveedor {proveedorProducto}, no al proveedor {proveedorID}.");
                        return false;
                    }
                }

                using var transaccion = conexion.BeginTransaction();
                long compraID;

                // Inserta la cabecera
                string insertCompra = @"
INSERT INTO Compra_Proveedor (Fecha, ProveedorID)
VALUES (@fecha, @proveedorID);
SELECT last_insert_rowid();";

                using (var cmdCompra = new SqliteCommand(insertCompra, conexion, transaccion))
                {
                    string fechaIso = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                    cmdCompra.Parameters.AddWithValue("@fecha", fechaIso);
                    cmdCompra.Parameters.AddWithValue("@proveedorID", proveedorID);
                    compraID = (long)cmdCompra.ExecuteScalar();
                }

                // Inserta los detalles con Fecha_Producto
                string insertDetalle = @"
INSERT INTO Compra_Detalle (CompraID, ProductoID, Cantidad, Cantidad_Medida, PrecioUnitario, Total_Producto, Fecha_Producto)
VALUES (@compraID, @productoID, @cantidad, @cantidadMedida, @precio, @totalProducto, @fechaProducto);";

                foreach (var item in productos)
                {
                    int totalProducto = (int)(item.cantidad * item.precio);
                    using var cmdDetalle = new SqliteCommand(insertDetalle, conexion, transaccion);
                    cmdDetalle.Parameters.AddWithValue("@compraID", compraID);
                    cmdDetalle.Parameters.AddWithValue("@productoID", item.productoID);
                    cmdDetalle.Parameters.AddWithValue("@cantidad", item.cantidad);
                    cmdDetalle.Parameters.AddWithValue("@cantidadMedida", item.cantidadMedida ?? "");
                    cmdDetalle.Parameters.AddWithValue("@precio", item.precio);
                    cmdDetalle.Parameters.AddWithValue("@totalProducto", totalProducto);
                    cmdDetalle.Parameters.AddWithValue("@fechaProducto", item.fechaProducto.ToString("yyyy-MM-dd")); // guardamos en ISO
                    cmdDetalle.ExecuteNonQuery();
                }

                transaccion.Commit();
                Debug.WriteLine("✔ Compra insertada correctamente.");
                return true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine("❌ Error al insertar compra:");
                Debug.WriteLine($"   ➤ Mensaje: {ex.Message}");
                return false;
            }
        }








        public static List<CompraCompleta> ObtenerComprasCompletas()
        {
            var compras = new List<CompraCompleta>();
            string rutaBD = A_Rutas.Ruta_DataBase.RutaCompletaBD;

            try
            {
                using var conexion = new SqliteConnection($"Data Source={rutaBD}");
                conexion.Open();

                // Traer encabezados con nombre de proveedor
                string queryProveedores = @"
SELECT cp.ID, cp.Fecha, cp.ProveedorID, p.Nombre_Proveedor 
FROM Compra_Proveedor cp
INNER JOIN Proveedores p ON cp.ProveedorID = p.ID;";

                using var cmdCompra = new SqliteCommand(queryProveedores, conexion);
                using var readerCompra = cmdCompra.ExecuteReader();

                var comprasTemp = new Dictionary<long, CompraCompleta>();

                while (readerCompra.Read())
                {
                    var compra = new CompraCompleta
                    {
                        Encabezado = new CompraProveedor
                        {
                            ID = readerCompra.GetInt64(0),
                            Fecha = DateTime.Parse(readerCompra.GetString(1)),
                            ProveedorID = readerCompra.GetInt32(2),
                            Nombre_Proveedor = readerCompra.IsDBNull(3) ? "" : readerCompra.GetString(3)
                        }
                    };

                    comprasTemp[compra.Encabezado.ID] = compra;
                }

                readerCompra.Close();

                // Traer detalles con validación de producto y proveedor
                string queryDetalles = @"
SELECT d.ID, d.CompraID, d.ProductoID, d.Cantidad, d.Cantidad_Medida, 
       d.PrecioUnitario, (d.Cantidad * d.PrecioUnitario) AS Total_Producto, 
       p.Nombre_Producto, p.ProveedorID
FROM Compra_Detalle d
INNER JOIN Productos p ON d.ProductoID = p.ID;";

                using var cmdDetalle = new SqliteCommand(queryDetalles, conexion);
                using var readerDetalle = cmdDetalle.ExecuteReader();

                while (readerDetalle.Read())
                {
                    long compraID = readerDetalle.GetInt64(1);
                    int productoProveedorID = readerDetalle.GetInt32(8); // Proveedor asociado al producto

                    if (comprasTemp.TryGetValue(compraID, out var compra))
                    {
                        // Validar que el producto pertenece al mismo proveedor de la compra
                        if (productoProveedorID != compra.Encabezado.ProveedorID)
                        {
                            Debug.WriteLine($"⚠ Producto {readerDetalle.GetString(7)} omitido: no pertenece al proveedor {compra.Encabezado.Nombre_Proveedor}");
                            continue;
                        }

                        var detalle = new CompraDetalle
                        {
                            ID = readerDetalle.GetInt64(0),
                            CompraID = compraID,
                            ProductoID = readerDetalle.GetInt32(2),
                            Cantidad = readerDetalle.GetInt32(3),
                            Cantidad_Medida = readerDetalle.IsDBNull(4) ? "" : readerDetalle.GetString(4),
                            PrecioUnitario = readerDetalle.GetInt32(5),
                            TotalProducto = readerDetalle.GetInt32(6),
                            NombreProducto = readerDetalle.IsDBNull(7) ? "" : readerDetalle.GetString(7)
                        };

                        compra.Detalles.Add(detalle);
                    }
                }

                compras.AddRange(comprasTemp.Values);
            }
            catch (Exception ex)
            {
                Debug.WriteLine("❌ Error al obtener compras:");
                Debug.WriteLine($"   ➤ {ex.Message}");
            }

            return compras;
        }


        public static List<CompraDetalle> ObtenerProductosPorProveedor(int proveedorID)
        {
            var resultado = new List<CompraDetalle>();
            string rutaBD = A_Rutas.Ruta_DataBase.RutaCompletaBD;

            try
            {
                using var conexion = new SqliteConnection($"Data Source={rutaBD}");
                conexion.Open();

                string query = @"
            SELECT ID, Nombre_Producto, ProveedorID
            FROM Productos
            WHERE ProveedorID = @proveedorID
            ORDER BY Nombre_Producto;";

                using var comando = new SqliteCommand(query, conexion);
                comando.Parameters.AddWithValue("@proveedorID", proveedorID);

                using var lector = comando.ExecuteReader();
                while (lector.Read())
                {
                    resultado.Add(new CompraDetalle
                    {
                        ProductoID = lector.GetInt32(0),
                        NombreProducto = lector.GetString(1)
                        // El resto de propiedades no se usan aquí
                    });
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("❌ Error al obtener productos por proveedor: " + ex.Message);
            }

            return resultado;
        }


       


        public static bool Eliminar_Compra_Proveedor(long compraID)
        {
            string rutaBD = A_Rutas.Ruta_DataBase.RutaCompletaBD;

            try
            {
                using var conexion = new SqliteConnection($"Data Source={rutaBD}");
                conexion.Open();
                using var transaccion = conexion.BeginTransaction();

                // Paso 1: Eliminar detalles vinculados
                string eliminarDetalles = @"DELETE FROM Compra_Detalle WHERE CompraID = @compraID;";
                using (var cmdDetalles = new SqliteCommand(eliminarDetalles, conexion, transaccion))
                {
                    cmdDetalles.Parameters.AddWithValue("@compraID", compraID);
                    cmdDetalles.ExecuteNonQuery();
                }

                // Paso 2: Eliminar la cabecera de la compra
                string eliminarCabecera = @"DELETE FROM Compra_Proveedor WHERE ID = @compraID;";
                using (var cmdCabecera = new SqliteCommand(eliminarCabecera, conexion, transaccion))
                {
                    cmdCabecera.Parameters.AddWithValue("@compraID", compraID);
                    cmdCabecera.ExecuteNonQuery();
                }

                transaccion.Commit();
                Debug.WriteLine($"✔ Compra ID {compraID} y sus detalles fueron eliminados.");
                return true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine("❌ Error al eliminar la compra:");
                Debug.WriteLine($"   ➤ {ex.Message}");
                return false;
            }
        }

        public static bool Editar_Compra_Proveedor(long compraID, int nuevoProveedorID, List<(int productoID, int cantidad, string cantidadMedida, decimal precio)> nuevosProductos)
        {
            string rutaBD = A_Rutas.Ruta_DataBase.RutaCompletaBD;

            try
            {
                using var conexion = new SqliteConnection($"Data Source={rutaBD}");
                conexion.Open();
                using var transaccion = conexion.BeginTransaction();

                // 1. Actualizar proveedor en Compra_Proveedor
                string sqlProveedor = @"
UPDATE Compra_Proveedor
SET ProveedorID = @proveedorID
WHERE ID = @id;";

                using (var cmd = new SqliteCommand(sqlProveedor, conexion, transaccion))
                {
                    cmd.Parameters.AddWithValue("@proveedorID", nuevoProveedorID);
                    cmd.Parameters.AddWithValue("@id", compraID);
                    cmd.ExecuteNonQuery();
                }

                // 2. Eliminar detalles antiguos
                string sqlBorrarDetalles = "DELETE FROM Compra_Detalle WHERE CompraID = @id;";
                using (var cmdDelete = new SqliteCommand(sqlBorrarDetalles, conexion, transaccion))
                {
                    cmdDelete.Parameters.AddWithValue("@id", compraID);
                    cmdDelete.ExecuteNonQuery();
                }

                // 3. Insertar nuevos detalles con Total_Producto calculado
                string sqlInsertDetalle = @"
INSERT INTO Compra_Detalle (CompraID, ProductoID, Cantidad, Cantidad_Medida, PrecioUnitario, Total_Producto)
VALUES (@compraID, @productoID, @cantidad, @cantidadMedida, @precio, @totalProducto);";

                foreach (var producto in nuevosProductos)
                {
                    int totalProducto = (int)(producto.cantidad * producto.precio);

                    using var cmdInsert = new SqliteCommand(sqlInsertDetalle, conexion, transaccion);
                    cmdInsert.Parameters.AddWithValue("@compraID", compraID);
                    cmdInsert.Parameters.AddWithValue("@productoID", producto.productoID);
                    cmdInsert.Parameters.AddWithValue("@cantidad", producto.cantidad);
                    cmdInsert.Parameters.AddWithValue("@cantidadMedida", producto.cantidadMedida ?? "");
                    cmdInsert.Parameters.AddWithValue("@precio", producto.precio);
                    cmdInsert.Parameters.AddWithValue("@totalProducto", totalProducto);
                    cmdInsert.ExecuteNonQuery();
                }

                transaccion.Commit();
                Debug.WriteLine($"✔ Compra ID {compraID} actualizada correctamente con Total_Producto.");
                return true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine("❌ Error al editar la compra:");
                Debug.WriteLine($"   ➤ {ex.Message}");
                return false;
            }
        }






        public static bool Eliminar_Producto_Detalle(long detalleID)
        {
            string rutaBD = A_Rutas.Ruta_DataBase.RutaCompletaBD;

            try
            {
                using var conexion = new SqliteConnection($"Data Source={rutaBD}");
                conexion.Open();

                string sql = @"DELETE FROM Compra_Detalle 
                       WHERE ID = @detalleID;";

                using var cmd = new SqliteCommand(sql, conexion);
                cmd.Parameters.AddWithValue("@detalleID", detalleID);

                int filas = cmd.ExecuteNonQuery();
                if (filas > 0)
                {
                    Debug.WriteLine($"✔ Detalle ID {detalleID} eliminado correctamente.");
                    return true;
                }
                else
                {
                    Debug.WriteLine($"⚠ No se encontró el detalle con ID {detalleID}.");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("❌ Error al eliminar producto del detalle:");
                Debug.WriteLine($"   ➤ {ex.Message}");
                return false;
            }
        }

        public static bool Editar_Detalle_Compra(long detalleID, int nuevaCantidad, decimal nuevoPrecioUnitario)
        {
            string rutaBD = A_Rutas.Ruta_DataBase.RutaCompletaBD;

            try
            {
                using var conexion = new SqliteConnection($"Data Source={rutaBD}");
                conexion.Open();

                string sql = @"
UPDATE Compra_Detalle
SET Cantidad = @cantidad,
    PrecioUnitario = @precioUnitario,
    Total_Producto = @totalProducto
WHERE ID = @detalleID;";

                using var cmd = new SqliteCommand(sql, conexion);
                cmd.Parameters.AddWithValue("@cantidad", nuevaCantidad);
                cmd.Parameters.AddWithValue("@precioUnitario", nuevoPrecioUnitario);
                cmd.Parameters.AddWithValue("@totalProducto", (int)(nuevaCantidad * nuevoPrecioUnitario));
                cmd.Parameters.AddWithValue("@detalleID", detalleID);

                int filasAfectadas = cmd.ExecuteNonQuery();
                if (filasAfectadas > 0)
                {
                    Debug.WriteLine($"✔ Detalle ID {detalleID} actualizado correctamente.");
                    return true;
                }
                else
                {
                    Debug.WriteLine($"⚠ No se encontró detalle con ID {detalleID} para actualizar.");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("❌ Error al actualizar detalle de compra:");
                Debug.WriteLine($"   ➤ {ex.Message}");
                return false;
            }
        }

       
        

    }
}
