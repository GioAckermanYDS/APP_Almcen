using appliquidez.Data_Viewe;
using appliquidez.Data_Viewe.A_Rutas;
using appliquidez.Data_Viewe.BD;
using appliquidez.Data_Viewe.Model_View;
using appliquidez.Page_View._1_Page_Apertura;
using appliquidez.Page_View._3_Page_Resumen_Semanal;
using Microsoft.Data.Sqlite;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading.Tasks;
using Windows.Devices.Enumeration;
using Windows.Foundation;
using Windows.Foundation.Collections;







namespace appliquidez.Page_View._2_Page_Proveedor
{
    /// <summary>
    /// An empty page that can be used on its own or navigated to within a Frame.
    /// </summary>
    public sealed partial class Main_Page_Proveedores : Page
    {
        #region constructor
        private ObservableCollection<string> productosAgregados = new();

        public Main_Page_Proveedores()
        {
            this.InitializeComponent();                    
            Lista_Productos_Proveedor.ItemsSource = productosAgregados;
            CargarProveedores();
           this.Loaded += (s, e) => EstablecerAlturaListView();

            
        }
        private List<Model_View_BD_Proveedor> proveedoresOriginales = new();


        private bool enProceso = false;

        public void fress()
        {
            if (enProceso) return;
            enProceso = true;

            Lista_Productos_Proveedor.ItemsSource = productosAgregados;
            proveedoresOriginales.Remove(proveedorSeleccionado);
            CargarProveedores();           
            enProceso = false;
        }


   
        public void CargarProveedores()
        {
            try
            {
                proveedoresOriginales = BD_Proveedor.Extracto_Proveedor();

                ListaProveedores.ItemsSource = proveedoresOriginales;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ Error en CargarProveedores - View_Categorias: {ex.Message}");
            }
        }



        private void EstablecerAlturaListView()
        {
            var ventana = App.VentanaPrincipal;
            if (ventana is null) return;

            double altoPantalla = ventana.Bounds.Height;

            double alturaMaxima = altoPantalla * 0.99;


            //Debug.WriteLine($"📏 Altura ajustada del contenedor Scroll = {alturaMaxima}");
        }



        #endregion

        #region Funciones de interfaz

        private void Ocultar_Agregar_Proveedor() 
        {
            Formulario_Proveedor_Datos.Visibility = Visibility.Collapsed;
            Formulario_Proveedor_Productos.Visibility = Visibility.Collapsed;
            Panel_Creacion_Proveedor.Visibility = Visibility.Collapsed;
            Formulario_Proveedor_Btn_Mostrar.Visibility = Visibility.Visible;
        }

        #endregion

        #region Botones  

       
        private void Cancelar_Proveedor_Despliegue_Interfaz(object sender, RoutedEventArgs e)
        {
            Formulario_Proveedor_Datos.Visibility = Visibility.Collapsed;
            Formulario_Proveedor_Productos.Visibility = Visibility.Collapsed;
            Panel_Creacion_Proveedor.Visibility = Visibility.Collapsed;
            Formulario_Proveedor_Btn_Mostrar.Visibility = Visibility.Visible;

            Nombre_Proveveedor.Text = "";
            Cel_Proveveedor.Text = "";
            Cedula_Proveveedor.Text = "";
            Correo_Proveveedor.Text = "";
            Direccion_Proveveedor.Text = "";

            Ingreso_Productos_Proveedor.Text = "";


            // Si tu ItemsSource es un ObservableCollection<string>
            if (Lista_Productos_Proveedor.ItemsSource is ObservableCollection<string> productos)
            {
                productos.Clear();
            }

            fress();

        }

        private void Agregar_Proveedor_Despliegue_Interfaz(object sender, RoutedEventArgs e)
        {
            Formulario_Proveedor_Datos.Visibility = Visibility.Visible;
            Formulario_Proveedor_Productos.Visibility = Visibility.Visible;
            Panel_Creacion_Proveedor.Visibility = Visibility.Visible;
            Formulario_Proveedor_Btn_Mostrar.Visibility = Visibility.Collapsed;

        }
        private void Agregar_Producto_Lista(object sender, RoutedEventArgs e)
        {
            string producto = Ingreso_Productos_Proveedor.Text.Trim();

            if (!string.IsNullOrEmpty(producto))
            {
                productosAgregados.Add(producto);
                Ingreso_Productos_Proveedor.Text = "";
               
            }
            else
            {
                Debug.WriteLine("⚠ El nombre del producto está vacío.");
            }
        }


        private async void Agregar_Proveedor_Producto(object sender, RoutedEventArgs e)
        {
            BD_Proveedor.Create_BD_Proveedor();

            async Task MostrarDialogoAsync(string titulo, string contenido)
            {
                var dialogo = new ContentDialog
                {
                    Title = titulo,
                    Content = contenido,
                    CloseButtonText = "OK",
                    XamlRoot = this.Content.XamlRoot,
                    RequestedTheme = ElementTheme.Default
                };

                await dialogo.ShowAsync();
            }

            try
            {
                string nombreProveedor = Nombre_Proveveedor.Text.Trim();               
                string numeroCelular = Cel_Proveveedor.Text.Trim();

                string cedulaProveedor = Cedula_Proveveedor.Text.Trim();
                string correoProveedor = Correo_Proveveedor.Text.Trim();
                string direccionProveedor = Direccion_Proveveedor.Text.Trim();


                if (string.IsNullOrEmpty(nombreProveedor))
                {
                    await MostrarDialogoAsync("Validación", "El nombre del proveedor es obligatorio.");
                    return;
                }

                int proveedorId = BD_Proveedor.InsertarProveedor(
     nombreProveedor,
     numeroCelular,
     cedulaProveedor,
     correoProveedor,
     direccionProveedor
 );


                if (proveedorId <= 0)
                {
                    await MostrarDialogoAsync("Error", "No se pudo registrar el proveedor.");
                    return;
                }

                foreach (var item in Lista_Productos_Proveedor.Items)
                {
                    string nombreProducto = item.ToString().Trim();                   

                    if (!string.IsNullOrEmpty(nombreProducto))
                    {
                        BD_Proveedor.InsertarProducto(nombreProducto, proveedorId);
                    }
                }
                Ocultar_Agregar_Proveedor();
               


                await MostrarDialogoAsync("Éxito", "✔ Proveedor y productos registrados correctamente.");

                Nombre_Proveveedor.Text = "";              
                Cel_Proveveedor.Text = "";
                Cedula_Proveveedor.Text = "";
                Correo_Proveveedor.Text = "";
                Direccion_Proveveedor.Text = "";

                Ingreso_Productos_Proveedor.Text = "";


                // Si tu ItemsSource es un ObservableCollection<string>
                if (Lista_Productos_Proveedor.ItemsSource is ObservableCollection<string> productos)
                {
                    productos.Clear();
                }


                fress();
            }
            catch (Exception ex)
            {
                //await MostrarDialogoAsync("Excepción", $"Ocurrió un error: {ex.Message}");
            }
            fress();
        }

        private void Lista_Productos_Proveedor_DoubleTapped(object sender, DoubleTappedRoutedEventArgs e)
        {
            var productoSeleccionado = Lista_Productos_Proveedor.SelectedItem as string;

            if (productoSeleccionado != null && productosAgregados.Contains(productoSeleccionado))
            {
                productosAgregados.Remove(productoSeleccionado);
                Debug.WriteLine($"🗑 Producto eliminado: {productoSeleccionado}");
            }
        }


        #endregion



        #region Carga de datos
        private Model_View_BD_Proveedor proveedorSeleccionado;
       
        private List<Model_View_BD_Producto> productosOriginales = new();
        private void ListaProveedores_RightTapped(object sender, RightTappedRoutedEventArgs e)
        {
            var elemento = (e.OriginalSource as FrameworkElement)?.DataContext as Model_View_BD_Proveedor;
            if (elemento == null)
                return;

            proveedorSeleccionado = elemento;

            var flyout = new MenuFlyout();

            var editarItem = new MenuFlyoutItem { Text = "Editar" };
            editarItem.Click += (s, args) =>
            {
                Debug.WriteLine($"📝 Editar proveedor ID: {proveedorSeleccionado.ID}");
                Editar_Proveedor_Interfaz();
            };

            var eliminarItem = new MenuFlyoutItem { Text = "Eliminar" };
            eliminarItem.Click += (s, args) =>
            {
                Debug.WriteLine($"🗑 Eliminar proveedor ID: {proveedorSeleccionado.ID}");
                Eliminar_Proveedor_Dialogo();
            };

            flyout.Items.Add(editarItem);
            flyout.Items.Add(eliminarItem);

            if (sender is FrameworkElement fe)
                flyout.ShowAt(fe, e.GetPosition(fe));
        }

        private void Editar_Proveedor_Interfaz()
        {
            Mostrar_Editor();
            if (proveedorSeleccionado == null)
            {
                Debug.WriteLine("⚠ No hay proveedor seleccionado.");
                return;
            }          

            Nombre_Proveveedor_Editar.Text = proveedorSeleccionado.Nombre_Proveedor;
            Cel_Proveveedor_Editar.Text = proveedorSeleccionado.Num_Celular_Proveedor;
            Cedula_Proveveedor_Editar.Text = proveedorSeleccionado.Cedula_Proveedor;
            Correo_Proveveedor_Editar.Text = proveedorSeleccionado.Correo_Proveedor;
            Direccion_Proveveedor_Editar.Text = proveedorSeleccionado.Direccion_Proveedor;

            productosOriginales.Clear();
            Lista_Productos_Proveedor_Editar.Items.Clear();

            foreach (var producto in BD_Proveedor.ObtenerPorProveedor(proveedorSeleccionado.ID))
            {
                var prod = new Model_View_BD_Producto
                {
                    ID_Producto = producto.ID,
                    Nombre_Producto = producto.Nombre_Producto
                };

                Lista_Productos_Proveedor_Editar.Items.Add(prod.Nombre_Producto);
                productosOriginales.Add(prod);
            }
        }

        private void Agregar_Proveedor_Producto_Edit(object sender, RoutedEventArgs e)
        {
            if (proveedorSeleccionado == null)
                return;

            bool proveedorActualizado = BD_Proveedor.ActualizarProveedor(
                proveedorSeleccionado.ID,
                Nombre_Proveveedor_Editar.Text,
                Cel_Proveveedor_Editar.Text,
                Cedula_Proveveedor_Editar.Text,
                Correo_Proveveedor_Editar.Text,
                Direccion_Proveveedor_Editar.Text
            );

            // Lista actual en pantalla
            var productosActuales = Lista_Productos_Proveedor_Editar.Items
                .Cast<string>()
                .ToList();

            // Detectar eliminados comparando con la lista original
            var productosEliminados = productosOriginales
                .Where(p => !productosActuales.Contains(p.Nombre_Producto))
                .ToList();

            foreach (var prod in productosEliminados)
            {
                BD_Proveedor.EliminarProductoDeProveedor(proveedorSeleccionado.ID, prod.Nombre_Producto);
                Debug.WriteLine($"🗑 Eliminado de BD: {prod.Nombre_Producto}");
            }

            // Detectar productos nuevos
            var productosNuevos = productosActuales
                .Where(nombre => !productosOriginales.Any(p => p.Nombre_Producto == nombre))
                .ToList();

            foreach (var nuevo in productosNuevos)
            {
                BD_Proveedor.InsertarProductoParaProveedor(proveedorSeleccionado.ID, nuevo);
                Debug.WriteLine($"➕ Agregado a BD: {nuevo}");
            }

            if (proveedorActualizado)
            {
                Debug.WriteLine("✔ Proveedor y productos actualizados correctamente.");
                CargarProveedores();
            }
            else
            {
                Debug.WriteLine("❌ No se pudo actualizar el proveedor.");
            }
            Ocultar_Editor();

            // Remover de la lista en memoria
            proveedoresOriginales.Remove(proveedorSeleccionado);

            // Opcional: recargar lista desde BD si se requiere
            CargarProveedores();
            fress();
          

        }

        private void Cancelar_Proveedor_Despliegue_Interfaz_Edit(object sender, RoutedEventArgs e)
        {
            Ocultar_Editor();
        }
        private void Agregar_Producto_Lista_Edit(object sender, RoutedEventArgs e)
        {
            string producto = Ingreso_Productos_Proveedor_Editar.Text.Trim();

            if (string.IsNullOrEmpty(producto))
                return; // No agregar vacíos

            // Evitar duplicados visuales
            bool yaExiste = Lista_Productos_Proveedor_Editar.Items
                .Cast<string>()
                .Any(p => p.Equals(producto, StringComparison.OrdinalIgnoreCase));

            if (yaExiste)
            {
                Debug.WriteLine($"⚠ El producto '{producto}' ya está en la lista.");
                Ingreso_Productos_Proveedor_Editar.Text = "";
                return;
            }

            Lista_Productos_Proveedor_Editar.Items.Add(producto);
            Ingreso_Productos_Proveedor_Editar.Text = "";
        }

        private void Lista_Productos_Proveedor_DoubleTapped_Edit(object sender, DoubleTappedRoutedEventArgs e)
        {
            var productoSeleccionado = Lista_Productos_Proveedor_Editar.SelectedItem as string;

            if (!string.IsNullOrEmpty(productoSeleccionado))
            {
                Lista_Productos_Proveedor_Editar.Items.Remove(productoSeleccionado);
                Debug.WriteLine($"🗑 Producto marcado para eliminar: {productoSeleccionado}");
            }
        }





        private void Eliminar_Proveedor_Dialogo()
        {
            if (proveedorSeleccionado == null)
            {
                Debug.WriteLine("⚠ No hay proveedor seleccionado.");
                return;
            }

            int idProveedor = proveedorSeleccionado.ID;
            Debug.WriteLine($"🔍 ID a eliminar: {idProveedor}");

            // Llamada directa al método estático
            bool eliminado = BD_Proveedor.EliminarProveedorYProductos(idProveedor);

            if (eliminado)
            {
                // Remover de la lista en memoria
                proveedoresOriginales.Remove(proveedorSeleccionado);

                // Opcional: recargar lista desde BD si se requiere
                CargarProveedores();

                Debug.WriteLine($"✔ Proveedor {proveedorSeleccionado.Nombre_Proveedor} eliminado correctamente.");
            }
            else
            {
                Debug.WriteLine($"❌ No se pudo eliminar el proveedor con ID {idProveedor}.");
            }

            proveedorSeleccionado = null;
            fress();
        }


        private void Ocultar_Editor()
        {
            Panel_Boton.Visibility = Visibility.Visible;
            Panel_Editar.Visibility = Visibility.Collapsed;
            Formulario_Proveedor_Datos_Editar.Visibility = Visibility.Collapsed;
            Formulario_Proveedor_Productos_Editar.Visibility = Visibility.Collapsed;
                                      
            Nombre_Proveveedor.Text = "";
            Cel_Proveveedor.Text = "";
            Cedula_Proveveedor.Text = "";
            Correo_Proveveedor.Text = "";
            Direccion_Proveveedor.Text = "";

            Ingreso_Productos_Proveedor.Text = "";


        }

        private void Mostrar_Editor()
        {

            Panel_Boton.Visibility = Visibility.Collapsed;
            Panel_Editar.Visibility = Visibility.Visible;
            Formulario_Proveedor_Datos_Editar.Visibility = Visibility.Visible;
            Formulario_Proveedor_Productos_Editar.Visibility = Visibility.Visible;

        }




        #endregion









    }
}
