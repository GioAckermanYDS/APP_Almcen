using System;
using System.IO;
namespace appliquidez.Data_Viewe.A_Rutas
{
    public static class Ruta_DataBase
    {
        public static string RutaCompletaBD => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "App_Liquidacion",
            "DataBase",
            "Database.db"
        );
    }
}
