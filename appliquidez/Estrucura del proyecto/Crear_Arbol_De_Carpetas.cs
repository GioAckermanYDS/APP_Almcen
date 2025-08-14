using System;
using System.IO;
using System.Text;

namespace appliquidez.Estrucura_del_proyecto
{
    class Crear_Arbol_De_Carpetas
    {
        private readonly string rutaRaiz = @"C:\Users\Gio\source\repos\appliquidez\appliquidez";
        private readonly string rutaSalida = @"C:\Users\Gio\source\repos\appliquidez\appliquidez\Estrucura del proyecto\estructura.txt";

        public void GenerarArbol()
        {
            try
            {
                var sb = new StringBuilder();
                ConstruirArbol(rutaRaiz, sb, 0);
                File.WriteAllText(rutaSalida, sb.ToString(), Encoding.UTF8);
                Console.WriteLine("Árbol de carpetas generado correctamente.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error al generar el árbol de carpetas: {ex.Message}");
            }
        }

        private void ConstruirArbol(string ruta, StringBuilder sb, int profundidad)
        {
            string indentacion = new string(' ', profundidad * 4);
            sb.AppendLine($"{indentacion}[{Path.GetFileName(ruta)}]");

            // Archivos en el directorio actual
            foreach (var archivo in Directory.GetFiles(ruta))
            {
                sb.AppendLine($"{indentacion}    {Path.GetFileName(archivo)}");
            }

            // Subdirectorios
            foreach (var subdirectorio in Directory.GetDirectories(ruta))
            {
                ConstruirArbol(subdirectorio, sb, profundidad + 1);
            }
        }
    }
}
