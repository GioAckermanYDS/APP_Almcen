using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace appliquidez.Data_Viewe.Model_View
{
    public class Model_View_BD_Proveedor
    {
        public int ID { get; set; }
        public string Nombre_Proveedor { get; set; }
        public string Num_Celular_Proveedor { get; set; }
        public string Cedula_Proveedor { get; set; }
        public string Correo_Proveedor { get; set; }
        public string Direccion_Proveedor { get; set; }

        // Lista de productos asociados a este proveedor
        public List<string> Productos { get; set; } = new();
    }

    public class Model_View_BD_Producto
    {
        public int ID_Producto { get; set; }
        public string Nombre_Producto { get; set; }
    }

}
