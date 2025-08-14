using System;
using System.Collections.Generic;
using System.Linq;

namespace appliquidez.Data_Viewe.Model_View
{
    public class CompraProveedor
    {
        public long ID { get; set; }
        public DateTime Fecha { get; set; }
        public int ProveedorID { get; set; }
        public string Nombre_Proveedor { get; set; }
    }

    public class CompraDetalle
    {
        public string Producto { get; set; }
        public long ID { get; set; }
        public long CompraID { get; set; }
        public int ProductoID { get; set; }

        // Cantidad adquirida
        public int Cantidad { get; set; }

        // Unidad de medida (kg, litros, unidades, etc.)
        public string Cantidad_Medida { get; set; }

        // Precio unitario del producto
        public int PrecioUnitario { get; set; }

        // Total por producto (Cantidad × PrecioUnitario)
        public int TotalProducto { get; set; }

        public string NombreProducto { get; set; }
    }

    public class CompraCompleta
    {
        public int IdCompra { get; set; }
        public string NombreProveedor { get; set; }
        public string Fecha { get; set; }

        public CompraProveedor Encabezado { get; set; }
        public List<CompraDetalle> Detalles { get; set; } = new();

        public CompraCompleta()
        {
            Encabezado = new CompraProveedor
            {
                Fecha = DateTime.Now
            };
            Detalles = new List<CompraDetalle>();
        }

        // Suma de precios unitarios (poco útil para totales reales)
        public decimal SumaPrecioUnitario =>
            Detalles?.Sum(d => d.PrecioUnitario) ?? 0;

        // Nuevo: total general de la compra
        public decimal TotalCompra =>
            Detalles?.Sum(d => d.TotalProducto) ?? 0;
    }

   
}
