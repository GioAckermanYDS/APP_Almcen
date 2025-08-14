using appliquidez.Data_Viewe.A_Rutas;
using appliquidez.Data_Viewe.BD;
using appliquidez.Estrucura_del_proyecto;
using appliquidez.Page_View._1_Page_Apertura;
using appliquidez.Page_View._2_Page_Proveedor;
using appliquidez.Page_View._3_Page_Resumen_Semanal;
using Microsoft.Data.Sqlite;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System;
using System.Diagnostics;
using System.IO;
using WinRT.Interop;

namespace appliquidez
{
    public sealed partial class MainWindow : Window
    {
        private int previousSelectedIndex = 0;

        // 🧠 Instancias persistentes de páginas (privadas)
        private Main_Page_Apertura aperturaPage;
        private Main_Page_Proveedores proveedoresPage;
        private Main_Page_Resumen_Semanal resumenSemanalPage;

        // 🌎 Instancias globales accesibles desde cualquier clase
        public static Main_Page_Apertura AperturaPageGlobal { get; private set; }
        public static Main_Page_Proveedores ProveedoresPageGlobal { get; private set; }
        public static Main_Page_Resumen_Semanal ResumenSemanalPageGlobal { get; private set; }

        public MainWindow()
        {
            Crear_Raiz_De_Carpeta_App();
            this.InitializeComponent();

            // ✅ Crear instancias una sola vez
            aperturaPage = new Main_Page_Apertura();
            proveedoresPage = new Main_Page_Proveedores();
            resumenSemanalPage = new Main_Page_Resumen_Semanal();

            // ✅ Guardar referencias globales
            AperturaPageGlobal = aperturaPage;
            ProveedoresPageGlobal = proveedoresPage;
            ResumenSemanalPageGlobal = resumenSemanalPage;

            // ✅ Página inicial
            ContentFrame.Content = aperturaPage;

            // Crear estructura de carpetas
            var generador = new Crear_Arbol_De_Carpetas();
            generador.GenerarArbol();

            // Ajustar tamaño ventana
            IntPtr hwnd = WindowNative.GetWindowHandle(this);
            WindowId windowId = Win32Interop.GetWindowIdFromWindow(hwnd);
            AppWindow appWindow = AppWindow.GetFromWindowId(windowId);

            if (appWindow != null)
            {
                appWindow.Resize(new Windows.Graphics.SizeInt32(1330, 550));
            }
        }

        private void Crear_Raiz_De_Carpeta_App()
        {
            string rutaBase = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "App_Liquidacion"
            );

            string rutaDataBase = Path.Combine(rutaBase, "DataBase");
            string rutaMultimedia = Path.Combine(rutaBase, "Multimedia");
            string archivoBD = Path.Combine(rutaDataBase, "Database.db");

            try
            {
                Directory.CreateDirectory(rutaDataBase);
                Directory.CreateDirectory(rutaMultimedia);

                // ❌ Ya no se crea archivo de texto vacío, SQLite lo creará automáticamente
            }
            catch (Exception ex)
            {
                Debug.WriteLine("❌ Error creando estructura de carpetas: " + ex.Message);
            }
        }

        private void SelectorBar2_SelectionChanged(SelectorBar sender, SelectorBarSelectionChangedEventArgs args)
        {
            // Evita que el evento corra antes de que las páginas estén listas
            if (aperturaPage == null || proveedoresPage == null || resumenSemanalPage == null)
                return;

            var selectedItem = sender.SelectedItem as SelectorBarItem;
            int currentSelectedIndex = sender.Items.IndexOf(selectedItem);

            object pageToLoad = null;

            switch (currentSelectedIndex)
            {
                case 0:
                    pageToLoad = aperturaPage;
                    break;

                case 1:
                    pageToLoad = proveedoresPage;
                    break;

                case 2:
                    pageToLoad = resumenSemanalPage;
                    break;

                default:
                    pageToLoad = aperturaPage;
                    break;
            }

            if (pageToLoad != null && ContentFrame.Content != pageToLoad)
            {
                previousSelectedIndex = currentSelectedIndex;
                ContentFrame.Content = pageToLoad;
            }
        }

    }
}
