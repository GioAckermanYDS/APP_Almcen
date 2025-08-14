using appliquidez.Data_Viewe.A_Rutas;
using appliquidez.Data_Viewe.BD;
using appliquidez.Data_Viewe.Model_View;
using appliquidez.Page_View._3_Page_Resumen_Semanal;
using Microsoft.Data.Sqlite;
using Microsoft.UI.Text;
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
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading.Tasks;
using Windows.Foundation;
using Windows.Foundation.Collections;
using static appliquidez.Page_View._3_Page_Resumen_Semanal.Main_Page_Resumen_Semanal;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace appliquidez.Page_View._1_Page_Apertura
{
    /// <summary>
    /// An empty page that can be used on its own or navigated to within a Frame.
    /// </summary>
    public sealed partial class Main_Page_Apertura : Page
    {


        #region CONSTRUCTOR
        public ObservableCollection<CompraCompleta> ComprasResumen { get; set; } = new();
        private List<CompraCompleta> respaldoFiltrado = new(); // respaldo interno
       

        public Main_Page_Apertura()
        {
            this.InitializeComponent();

            // Obtener todas las compras y cargarlas a la colección observable
            var compras = BD_Compra_Proveedor.ObtenerComprasCompletas();
            foreach (var compra in compras)
            {
                ComprasResumen.Add(compra);
            }

            // Guardar respaldo inicial para el filtro por texto
            respaldoFiltrado = compras.ToList();

            // Aplicar filtro de texto si ya hay texto escrito (útil si es llamado desde otro lado)
            AplicarFiltroTexto(FiltroTextoBox.Text?.Trim().ToLower());

            // Solo asignar una vez el ItemsSource
            lvComprasResumen.ItemsSource = ComprasResumen;


            PrecioBoxEdit_list.TextChanged += OnPrecioOCantidadChanged;
            CantidadBoxEdit_list.TextChanged += OnPrecioOCantidadChanged;

             FechaDesde.DateChanged += FechaRango_DateChanged;
            FechaHasta.DateChanged += FechaRango_DateChanged;

            ActualizarResumenUI();

           

        }



        #endregion

        #region Funciones de Carga Data


        public void Refres()
        {
            var compras = BD_Compra_Proveedor.ObtenerComprasCompletas();
         

            ComprasResumen.Clear();
            foreach (var compra in compras)
            {
                ComprasResumen.Add(compra);
            }         
            CalcularSumaTotalDeProductos();
            ActualizarDetallesCompra();

            


        }


        private void CalcularSumaTotalDeProductos()
        {
            decimal total = ComprasResumen
                .Where(c => c.Detalles != null)
                .SelectMany(c => c.Detalles)
                .Sum(d => d.PrecioUnitario);

            txtTotalPrecios.Text = $"Total: {Math.Floor(total):C0}";
        }


        private void ActualizarResumenProveedores()
        {
            Total_Provedores.Text = $" {ComprasResumen.Count}";
        }

       


        private void ActualizarResumenUI()
        {
           
            CalcularSumaTotalDeProductos();
            ActualizarResumenProveedores();
        }


        #endregion

        #region Botones

        public List<string> Unidades { get; } = new() { "KL", "Mj", "Blt" };

        // Colección observable para la lista de productos agregados
        public ObservableCollection<CompraDetalle> ListaProductosData { get; set; } = new();

        private int ObtenerProductoID(string nombreProducto, int proveedorID)
        {
            string rutaBD = Ruta_DataBase.RutaCompletaBD;
            using var conexion = new SqliteConnection($"Data Source={rutaBD}");
            conexion.Open();

            // Normalizamos: TRIM y comparación case-insensitive (NOCASE)
            string sql = @"
        SELECT ID
        FROM Productos
        WHERE TRIM(Nombre_Producto) = TRIM(@nombre) AND ProveedorID = @proveedorID
        COLLATE NOCASE
        LIMIT 1;
    ";

            using var cmd = new SqliteCommand(sql, conexion);
            cmd.Parameters.AddWithValue("@nombre", nombreProducto ?? "");
            cmd.Parameters.AddWithValue("@proveedorID", proveedorID);

            var result = cmd.ExecuteScalar();
            return result != null ? Convert.ToInt32(result) : -1;
        }

        #region Btn_Agregar 
        private void CantidadBox_TextChanged(object s, TextChangedEventArgs e) => CalcularTotal();
        private void PrecioBox_TextChanged(object s, TextChangedEventArgs e) => CalcularTotal();
        private void BtnAgregarProducto_Click(object s, RoutedEventArgs e) => AgregarProducto();

        private void ProveedorComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ProveedorComboBox.SelectedItem is Model_View_BD_Proveedor proveedorSeleccionado)
            {
                // proveedorSeleccionado.Productos es List<string> según tu modelo actual
                ProductoComboBox.ItemsSource = proveedorSeleccionado.Productos;
                ProductoComboBox.SelectedIndex = -1;
            }
            else
            {
                ProductoComboBox.ItemsSource = null;
            }
        }


        private async void Btn_Apertura_venta(object sender, RoutedEventArgs e)
        {
            // Limpiar lista de productos temporales al abrir el diálogo
            ListaProductosData.Clear();

            // Cargar proveedores (ya incluye lista de nombres de productos)
            ProveedorComboBox.ItemsSource = BD_Proveedor.Extracto_Proveedor();
            ProveedorComboBox.DisplayMemberPath = "Nombre_Proveedor";
            ProveedorComboBox.SelectedValuePath = "ID";

            // Manejo centralizado del SelectionChanged: evitamos duplicar handlers
            ProveedorComboBox.SelectionChanged -= ProveedorComboBox_SelectionChanged;
            ProveedorComboBox.SelectionChanged += ProveedorComboBox_SelectionChanged;

            // Enlazar ListView a la colección observable (solo una vez)
            ListaProductos.ItemsSource = ListaProductosData;

            // Suscribir handlers de texto/Click (evitamos duplicados)
            CantidadBox.TextChanged -= CantidadBox_TextChanged;
            CantidadBox.TextChanged += CantidadBox_TextChanged;

            PrecioBox.TextChanged -= PrecioBox_TextChanged;
            PrecioBox.TextChanged += PrecioBox_TextChanged;

            BtnAgregarProducto.Click -= BtnAgregarProducto_Click;
            BtnAgregarProducto.Click += BtnAgregarProducto_Click;

            // Mostrar diálogo
            var resultado = await CompraDialog.ShowAsync();

            if (resultado == ContentDialogResult.Primary)
            {
                var proveedorID = (ProveedorComboBox.SelectedItem as Model_View_BD_Proveedor)?.ID ?? 0;

                // Antes de intentar guardar: validar que hay productos en la lista
                if (ListaProductosData == null || ListaProductosData.Count == 0)
                {
                    Debug.WriteLine("❌ No hay productos agregados para guardar.");
                    return;
                }

                // Convertir ListaProductosData a lista de tuplas para InsertarDatosCompra (incluyendo Fecha_Producto)
                var productos = ListaProductosData.Select(p =>
                    (p.ProductoID, p.Cantidad, p.Cantidad_Medida, (decimal)p.PrecioUnitario, DateTime.Now)
                ).ToList();

                bool insertado = BD_Compra_Proveedor.InsertarDatosCompra(proveedorID, productos);

                if (insertado)
                {
                    Debug.WriteLine("✔ Compra guardada en la base de datos.");
                    // Opcional: limpiar la lista después de guardar
                    ListaProductosData.Clear();
                    Refres();
                }
                else
                {
                    Debug.WriteLine("❌ Error al guardar la compra en la base de datos.");
                }
            }

            Refres();
        }



        private void AgregarProducto()
        {
            // Validaciones básicas
            if (ProductoComboBox.SelectedItem == null ||
                UnidadComboBox.SelectedItem == null ||
                !int.TryParse(CantidadBox.Text, out int cantidad) ||
                !decimal.TryParse(PrecioBox.Text, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal precio))
            {
                Debug.WriteLine("❌ Datos inválidos al intentar agregar producto.");
                return;
            }

            // Tomamos el nombre del producto desde el combo (lista de strings)
            string nombreProducto = ProductoComboBox.SelectedItem?.ToString()?.Trim() ?? "";

            if (string.IsNullOrWhiteSpace(nombreProducto))
            {
                Debug.WriteLine("❌ Nombre de producto inválido.");
                return;
            }

            // Obtener ID real del producto en la BD según el proveedor seleccionado
            int proveedorID = (ProveedorComboBox.SelectedItem as Model_View_BD_Proveedor)?.ID ?? 0;
            if (proveedorID <= 0)
            {
                Debug.WriteLine("❌ No se ha seleccionado un proveedor válido.");
                return;
            }

            int productoID = ObtenerProductoID(nombreProducto, proveedorID);
            if (productoID <= 0)
            {
                Debug.WriteLine($"❌ Producto '{nombreProducto}' no encontrado en la BD para el proveedor {proveedorID}.");
                return;
            }

            // Calcular totales
            int precioEntero = (int)Math.Round(precio);
            int totalProducto = cantidad * precioEntero;

            // Crear y agregar el detalle a la lista observable
            var nuevoDetalle = new CompraDetalle
            {
                ProductoID = productoID,
                NombreProducto = nombreProducto,
                Cantidad_Medida = UnidadComboBox.SelectedItem.ToString(),
                Cantidad = cantidad,
                PrecioUnitario = precioEntero,
                TotalProducto = totalProducto
            };

            ListaProductosData.Add(nuevoDetalle);
            ActualizarTotalGeneral();

            // Limpiar UI (preparo para agregar otro)
            ProductoComboBox.SelectedIndex = -1;
            UnidadComboBox.SelectedIndex = -1;
            CantidadBox.Text = "";
            PrecioBox.Text = "";
            TotalBox.Text = "";
        }

        private void ActualizarTotalGeneral()
        {
            var totalGeneral = ListaProductosData.Sum(p => p.TotalProducto);
            TotalBox.Text = totalGeneral.ToString("N0", new CultureInfo("es-CO"));
        }

        private void CalcularTotal()
        {
            if (decimal.TryParse(CantidadBox.Text, out decimal cantidad) &&
                decimal.TryParse(PrecioBox.Text, out decimal precio))
            {
                var total = cantidad * precio;
                TotalBox.Text = total.ToString("N0", new CultureInfo("es-CO"));
            }
            else
            {
                TotalBox.Text = "";
            }
        }


        #endregion

        #region Btn_Editar

        // Colección observable para el ContentDialog de edición
        public ObservableCollection<CompraDetalle> ListaProductosDataEdit { get; set; } = new();

        private async void EditarCompra(CompraCompleta compra)
        {
            if (compra == null || compra.Encabezado == null)
                return;

            // Limpiar y preparar lista de productos en edición
            ListaProductosDataEdit.Clear();

            // Mostrar nombre del proveedor (solo lectura)
            ProveedorTextBlockEdit.Visibility = Visibility.Visible;
            ProveedorTextBlockEdit.Text = compra.Encabezado.Nombre_Proveedor ?? "Proveedor desconocido";

            // Cargar productos actuales de la compra
            foreach (var d in compra.Detalles)
            {
                ListaProductosDataEdit.Add(new CompraDetalle
                {
                    ProductoID = d.ProductoID,
                    NombreProducto = d.NombreProducto,
                    Cantidad_Medida = d.Cantidad_Medida,
                    Cantidad = d.Cantidad,
                    PrecioUnitario = d.PrecioUnitario,
                    TotalProducto = d.TotalProducto
                });
            }

            // Configurar ListView
            ListaProductosEdit.ItemsSource = ListaProductosDataEdit;

            // Configurar ComboBoxes y TextBoxes para agregar/editar productos
            ProductoComboBoxEdit.ItemsSource = BD_Compra_Proveedor.ObtenerProductosPorProveedor(compra.Encabezado.ProveedorID);
            ProductoComboBoxEdit.DisplayMemberPath = "NombreProducto";
            ProductoComboBoxEdit.SelectedValuePath = "ProductoID";

            UnidadComboBoxEdit.ItemsSource = Unidades;

            CantidadBoxEdit.TextChanged -= CantidadBoxEdit_TextChanged;
            CantidadBoxEdit.TextChanged += CantidadBoxEdit_TextChanged;

            PrecioBoxEdit.TextChanged -= PrecioBoxEdit_TextChanged;
            PrecioBoxEdit.TextChanged += PrecioBoxEdit_TextChanged;

            BtnAgregarProductoEdit.Click -= BtnAgregarProductoEdit_Click;
            BtnAgregarProductoEdit.Click += BtnAgregarProductoEdit_Click;

            // Mostrar diálogo de edición
            var resultado = await CompraDialogEdit.ShowAsync();

            if (resultado == ContentDialogResult.Primary)
            {
                if (ListaProductosDataEdit.Count == 0)
                {
                    Debug.WriteLine("❌ No hay productos para guardar en la edición.");
                    return;
                }

                try
                {
                    string rutaBD = Ruta_DataBase.RutaCompletaBD;
                    using var conexion = new SqliteConnection($"Data Source={rutaBD}");
                    conexion.Open();
                    using var transaccion = conexion.BeginTransaction();

                    // 1. Eliminar detalles previos
                    string deleteDetalles = "DELETE FROM Compra_Detalle WHERE CompraID = @id";
                    using (var cmdDelete = new SqliteCommand(deleteDetalles, conexion, transaccion))
                    {
                        cmdDelete.Parameters.AddWithValue("@id", compra.Encabezado.ID);
                        cmdDelete.ExecuteNonQuery();
                    }

                    // 2. Insertar nuevos detalles
                    string insertDetalle = @"
                INSERT INTO Compra_Detalle (CompraID, ProductoID, Cantidad, Cantidad_Medida, PrecioUnitario, Total_Producto)
                VALUES (@compraID, @productoID, @cantidad, @cantidadMedida, @precio, @totalProducto)";
                    foreach (var item in ListaProductosDataEdit)
                    {
                        using var cmdDetalle = new SqliteCommand(insertDetalle, conexion, transaccion);
                        cmdDetalle.Parameters.AddWithValue("@compraID", compra.Encabezado.ID);
                        cmdDetalle.Parameters.AddWithValue("@productoID", item.ProductoID);
                        cmdDetalle.Parameters.AddWithValue("@cantidad", item.Cantidad);
                        cmdDetalle.Parameters.AddWithValue("@cantidadMedida", item.Cantidad_Medida ?? "");
                        cmdDetalle.Parameters.AddWithValue("@precio", item.PrecioUnitario);
                        cmdDetalle.Parameters.AddWithValue("@totalProducto", item.TotalProducto);
                        cmdDetalle.ExecuteNonQuery();
                    }

                    transaccion.Commit();

                    Debug.WriteLine("✔ Compra editada correctamente.");
                    Refres();
                }
                catch (Exception ex)
                {
                    Debug.WriteLine("❌ Error al editar la compra: " + ex.Message);
                }
            }
        }

        // Handlers auxiliares para edición
        private void CantidadBoxEdit_TextChanged(object sender, TextChangedEventArgs e) => CalcularTotalEdit();
        private void PrecioBoxEdit_TextChanged(object sender, TextChangedEventArgs e) => CalcularTotalEdit();

        private void BtnAgregarProductoEdit_Click(object sender, RoutedEventArgs e)
        {
            if (ProductoComboBoxEdit.SelectedItem == null ||
                UnidadComboBoxEdit.SelectedItem == null ||
                !int.TryParse(CantidadBoxEdit.Text, out int cantidad) ||
                !decimal.TryParse(PrecioBoxEdit.Text, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal precio))
            {
                Debug.WriteLine("❌ Datos inválidos al intentar agregar producto en edición.");
                return;
            }

            var productoSeleccionado = ProductoComboBoxEdit.SelectedItem as dynamic;
            int productoID = productoSeleccionado?.ProductoID ?? 0;
            string nombreProducto = productoSeleccionado?.NombreProducto ?? "";

            if (productoID <= 0 || string.IsNullOrWhiteSpace(nombreProducto))
            {
                Debug.WriteLine("❌ Producto inválido en edición.");
                return;
            }

            int precioEntero = (int)Math.Round(precio);
            int totalProducto = cantidad * precioEntero;

            ListaProductosDataEdit.Add(new CompraDetalle
            {
                ProductoID = productoID,
                NombreProducto = nombreProducto,
                Cantidad_Medida = UnidadComboBoxEdit.SelectedItem.ToString(),
                Cantidad = cantidad,
                PrecioUnitario = precioEntero,
                TotalProducto = totalProducto
            });

            ActualizarTotalGeneralEdit();

            // Limpiar campos
            ProductoComboBoxEdit.SelectedIndex = -1;
            UnidadComboBoxEdit.SelectedIndex = -1;
            CantidadBoxEdit.Text = "";
            PrecioBoxEdit.Text = "";
            TotalBoxEdit.Text = "";
        }

        private void ActualizarTotalGeneralEdit()
        {
            var totalGeneral = ListaProductosDataEdit.Sum(p => p.TotalProducto);
            TotalBoxEdit.Text = totalGeneral.ToString("N0", new CultureInfo("es-CO"));
        }

        private void CalcularTotalEdit()
        {
            if (decimal.TryParse(CantidadBoxEdit.Text, out decimal cantidad) &&
                decimal.TryParse(PrecioBoxEdit.Text, out decimal precio))
            {
                var total = cantidad * precio;
                TotalBoxEdit.Text = total.ToString("N0", new CultureInfo("es-CO"));
            }
            else
            {
                TotalBoxEdit.Text = "";
            }
        }

        #endregion

        #region Eliminar

        private async void EliminarCompra(CompraCompleta compra)
        {
            long id = compra.Encabezado.ID;

            var dialog = new ContentDialog
            {
                Title = "Confirmar eliminación",
                Content = $"¿Estás seguro de eliminar la compra con ID {id}?",
                PrimaryButtonText = "Eliminar",
                CloseButtonText = "Cancelar",
                DefaultButton = ContentDialogButton.Close,
                XamlRoot = this.Content.XamlRoot
            };

            var result = await dialog.ShowAsync();

            if (result != ContentDialogResult.Primary)
                return;

            // Usar método de base de datos
            bool eliminado = BD_Compra_Proveedor.Eliminar_Compra_Proveedor(id);

            if (eliminado)
            {
                Debug.WriteLine($"✔ Compra con ID {id} eliminada correctamente desde la base de datos.");

                // Eliminar también del ObservableCollection
                var item = ComprasResumen.FirstOrDefault(c => c.Encabezado.ID == id);
                if (item != null)
                    ComprasResumen.Remove(item);

                Refres();
            }
            else
            {
                Debug.WriteLine($"❌ No se pudo eliminar la compra con ID {id}.");
                var errorDialog = new ContentDialog
                {
                    Title = "Error",
                    Content = "No se pudo eliminar la compra. Revisa los registros o vuelve a intentarlo.",
                    CloseButtonText = "Cerrar",
                    XamlRoot = this.Content.XamlRoot
                };
                await errorDialog.ShowAsync();
            }

            Refres();

        }

        #endregion

        #region evento segunda lista 

        private void OnPrecioOCantidadChanged(object sender, TextChangedEventArgs e)
        {
            if (int.TryParse(PrecioBoxEdit_list.Text, out int precio) &&
                int.TryParse(CantidadBoxEdit_list.Text, out int cantidad))
            {
                int total = precio * cantidad;
                Total_list.Text = total.ToString();
            }
            else
            {
                Total_list.Text = "0";
            }
        }


        private void EliminarDetalle(CompraDetalle detalle)
        {
            if (detalle == null) return;

            // Eliminar de BD primero
            if (BD_Compra_Proveedor.Eliminar_Producto_Detalle(detalle.ID))
            {
                // Luego eliminar de la colección enlazada
              
                Debug.WriteLine($"🗑 Producto '{detalle.NombreProducto}' eliminado correctamente. en codeeeeeeee");
                ActualizarDetallesCompra();


            }
            else
            {
                Debug.WriteLine("Error al eliminar en BD.");
            }
        }

        private async Task EditarDetalle(CompraDetalle detalle)
        {
            if (detalle == null) return;

           
            PrecioBoxEdit_list.Text = detalle.PrecioUnitario.ToString();
            CantidadBoxEdit_list.Text = detalle.Cantidad.ToString();

            if (int.TryParse(PrecioBoxEdit_list.Text, out int precio) &&
     int.TryParse(CantidadBoxEdit_list.Text, out int cantidad))
            {
                int total = precio * cantidad;
                Total_list.Text = total.ToString();
            }
            else
            {
                Total_list.Text = "0";
            }


            var resultado = await CompraDialogEdit_list.ShowAsync();

            if (resultado == ContentDialogResult.Primary)
            {
                if (!int.TryParse(CantidadBoxEdit_list.Text, out int nuevaCantidad) || nuevaCantidad <= 0)
                {
                    Debug.WriteLine("Cantidad inválida.");
                    return;
                }

                if (!decimal.TryParse(PrecioBoxEdit_list.Text, out decimal nuevoPrecio) || nuevoPrecio < 0)
                {
                    Debug.WriteLine("Precio inválido.");
                    return;
                }

                bool actualizado = BD_Compra_Proveedor.Editar_Detalle_Compra(
                    detalle.ID,
                    nuevaCantidad,
                    nuevoPrecio
                );

                if (actualizado)
                {
                    Debug.WriteLine($"✔ Detalle ID {detalle.ID} actualizado.");
                    ActualizarDetallesCompra();
                }
                else
                {
                    Debug.WriteLine("❌ Error al actualizar el detalle en BD.");
                }
            }
        }



        // En el evento RightTapped llamas a este método:

        private async void lvDetallesCompra_RightTapped(object sender, RightTappedRoutedEventArgs e)
        {
            if ((e.OriginalSource as FrameworkElement)?.DataContext is not CompraDetalle elemento)
                return;

            var menu = new MenuFlyout();

            var editarItem = new MenuFlyoutItem { Text = "Editar" };
            editarItem.Click += async (s, args) =>
            {
                await EditarDetalle(elemento);
            };

            var eliminarItem = new MenuFlyoutItem { Text = "Eliminar" };
            eliminarItem.Click += async (s, args) =>
            {
                var dialog = new ContentDialog
                {
                    Title = "Confirmar eliminación",
                    Content = $"¿Eliminar el producto '{elemento.NombreProducto}'?",
                    PrimaryButtonText = "Eliminar",
                    CloseButtonText = "Cancelar",
                    XamlRoot = this.Content.XamlRoot
                };

                var result = await dialog.ShowAsync();
                if (result != ContentDialogResult.Primary)
                    return;

                EliminarDetalle(elemento);
            };

            menu.Items.Add(editarItem);
            menu.Items.Add(eliminarItem);

            menu.ShowAt((FrameworkElement)sender, e.GetPosition((UIElement)sender));
        }


        private void ActualizarDetallesCompra()
        {
            if (lvComprasResumen.SelectedItem is CompraCompleta compraSeleccionada)
            {
                // Obtener compras completas actualizadas desde BD
                var comprasActualizadas = BD_Compra_Proveedor.ObtenerComprasCompletas();

                // Buscar la compra seleccionada actualizada
                var compraActualizada = comprasActualizadas.FirstOrDefault(c => c.Encabezado.ID == compraSeleccionada.Encabezado.ID);

                if (compraActualizada != null)
                {
                    // Actualizar el detalle de la compra seleccionada en el origen observable (ComprasResumen)
                    int indice = ComprasResumen.IndexOf(compraSeleccionada);
                    if (indice >= 0)
                    {
                        ComprasResumen[indice] = compraActualizada;
                    }

                    // Asignar detalles actualizados a lvDetallesCompra para refrescar UI
                    lvDetallesCompra.ItemsSource = null;
                    lvDetallesCompra.ItemsSource = compraActualizada.Detalles;
                }
            }
            else
            {
                lvDetallesCompra.ItemsSource = null;
            }
        }






        #endregion

        private void ListaProductos_DoubleTapped(object sender, DoubleTappedRoutedEventArgs e)
        {
            if (ListaProductos.SelectedItem is CompraDetalle productoSeleccionado)
            {

                Debug.WriteLine($"🗑 Eliminando producto: margds {productoSeleccionado.NombreProducto}");

                ListaProductosData.Remove(productoSeleccionado);
                Refres();
                ActualizarTotalGeneral();
            }
        }

        private void lvComprasResumen_RightTapped(object sender, RightTappedRoutedEventArgs e)
        {
            // Verificamos que el clic sea sobre un item válido
            var elemento = (e.OriginalSource as FrameworkElement)?.DataContext as CompraCompleta;
            if (elemento == null) return; // Si no hay un item válido, no hacemos nada

            // Creamos el menú contextual
            var menu = new MenuFlyout();

            var editarItem = new MenuFlyoutItem { Text = "Editar" };
            editarItem.Click += (s, args) => EditarCompra(elemento);

            var eliminarItem = new MenuFlyoutItem { Text = "Eliminar" };
            eliminarItem.Click += (s, args) => EliminarCompra(elemento);

            menu.Items.Add(editarItem);
            menu.Items.Add(eliminarItem);

            // Mostramos el menú contextual en la posición del mouse
            menu.ShowAt((FrameworkElement)sender, e.GetPosition((UIElement)sender));
        }

        #endregion

        #region Funciones Sistema

        private void lvComprasResumen_DoubleTapped(object sender, DoubleTappedRoutedEventArgs e)
        {
            if (lvComprasResumen.SelectedItem is CompraCompleta compra)
            {
                // Asignar los detalles de esa compra al segundo ListView
                lvDetallesCompra.ItemsSource = compra.Detalles;
            }
        }

        // Suscribir en constructor o XAML los eventos DateChanged:
      

        private void FechaRango_DateChanged(CalendarDatePicker sender, CalendarDatePickerDateChangedEventArgs args)
        {
            FiltrarResumenPorRangoFecha();
        }

        private void FiltrarResumenPorRangoFecha()
        {
            DateTime? fechaDesde = FechaDesde.Date?.Date;
            DateTime? fechaHasta = FechaHasta.Date?.Date;

            if (fechaDesde == null && fechaHasta == null)
            {
                // Mostrar todo si no hay fechas
                var todas = BD_Compra_Proveedor.ObtenerComprasCompletas();
                ComprasResumen.Clear();
                foreach (var compra in todas)
                    ComprasResumen.Add(compra);
                respaldoFiltrado = ComprasResumen.ToList();
                AplicarFiltroTexto(FiltroTextoBox.Text?.Trim().ToLower());
                ActualizarResumenUI();
                return;
            }

            if (fechaDesde != null && fechaHasta != null && fechaDesde > fechaHasta)
            {
                // Rango inválido, mostramos vacío
                ComprasResumen.Clear();
                respaldoFiltrado = new List<CompraCompleta>();
                ActualizarResumenUI();
                return;
            }

            var todasLasCompras = BD_Compra_Proveedor.ObtenerComprasCompletas();

            var comprasFiltradas = todasLasCompras.Where(c =>
                (fechaDesde == null || c.Encabezado.Fecha.Date >= fechaDesde) &&
                (fechaHasta == null || c.Encabezado.Fecha.Date <= fechaHasta))
                .ToList();

            ComprasResumen.Clear();
            foreach (var compra in comprasFiltradas)
                ComprasResumen.Add(compra);

            respaldoFiltrado = comprasFiltradas.ToList();
            AplicarFiltroTexto(FiltroTextoBox.Text?.Trim().ToLower());
            ActualizarResumenUI();
        }




        private void FechaPicker_Resumen_DateChanged(CalendarDatePicker sender, CalendarDatePickerDateChangedEventArgs args)
        {
            if (args.NewDate.HasValue)
            {
                FiltrarResumenPorFecha(args.NewDate.Value.Date);
                
            }
            else
            {
                var todas = BD_Compra_Proveedor.ObtenerComprasCompletas();
                ComprasResumen.Clear();
                foreach (var compra in todas)
                {
                    ComprasResumen.Add(compra);
                }
            }
        }

        private void FiltrarResumenPorFecha(DateTime fecha)
        {
            Debug.WriteLine($"📅 Filtrando resumen por fecha: {fecha:yyyy-MM-dd}");

            var todasLasCompras = BD_Compra_Proveedor.ObtenerComprasCompletas();

            var comprasFiltradas = todasLasCompras
                .Where(c => c.Encabezado != null && c.Encabezado.Fecha.Date == fecha)
                .ToList();

            Debug.WriteLine($"🔎 Compras encontradas: {comprasFiltradas.Count}");

            ComprasResumen.Clear();
            foreach (var compra in comprasFiltradas)
            {
                ComprasResumen.Add(compra);
            }

            // ✅ Guardar respaldo para el filtro de texto y aplicar texto actual
            respaldoFiltrado = comprasFiltradas.ToList();
            AplicarFiltroTexto(FiltroTextoBox.Text?.Trim().ToLower());

            ActualizarResumenUI();
        }



        private void FechaSemana_Resumen_DateChanged(CalendarDatePicker sender, CalendarDatePickerDateChangedEventArgs args)
        {
            if (args.NewDate.HasValue)
            {
                DateTime fechaSeleccionada = args.NewDate.Value.Date;
                FiltrarResumenPorSemana(fechaSeleccionada);
            }
            else
            {
                var todas = BD_Compra_Proveedor.ObtenerComprasCompletas();
                ComprasResumen.Clear();
                foreach (var compra in todas)
                {
                    ComprasResumen.Add(compra);
                }

                respaldoFiltrado = todas.ToList();
                AplicarFiltroTexto(FiltroTextoBox.Text?.Trim().ToLower());
                ActualizarResumenUI();

            }
        }

        private void FiltrarResumenPorSemana(DateTime fecha)
        {
            int diasDesdeLunes = ((int)fecha.DayOfWeek + 6) % 7;
            DateTime lunes = fecha.AddDays(-diasDesdeLunes).Date;
            DateTime domingo = lunes.AddDays(6).Date;

            Debug.WriteLine($"📅 Semana: {lunes:yyyy-MM-dd} - {domingo:yyyy-MM-dd}");

            var todasLasCompras = BD_Compra_Proveedor.ObtenerComprasCompletas();

            var comprasFiltradas = todasLasCompras
                .Where(c => c.Encabezado != null &&
                            c.Encabezado.Fecha.Date >= lunes &&
                            c.Encabezado.Fecha.Date <= domingo)
                .ToList();

            Debug.WriteLine($"🔎 Compras encontradas: {comprasFiltradas.Count}");

            ComprasResumen.Clear();
            foreach (var compra in comprasFiltradas)
            {
                ComprasResumen.Add(compra);
            }

            // ✅ Guardar respaldo y aplicar filtro de texto actual
            respaldoFiltrado = comprasFiltradas.ToList();
            AplicarFiltroTexto(FiltroTextoBox.Text?.Trim().ToLower());

            ActualizarResumenUI();
        }


        private void FiltroTextoBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            string filtro = FiltroTextoBox.Text?.Trim().ToLower();

            AplicarFiltroTexto(filtro);
        }

      

        private void AplicarFiltroTexto(string filtroTexto)
        {
            // Si no hay texto, restaurar respaldo
            if (string.IsNullOrWhiteSpace(filtroTexto))
            {
                ComprasResumen.Clear();
                foreach (var compra in respaldoFiltrado)
                {
                    ComprasResumen.Add(compra);
                }

                ActualizarResumenUI();
                return;
            }

            var palabras = filtroTexto.Split(' ', StringSplitOptions.RemoveEmptyEntries);

            var resultados = respaldoFiltrado.Where(compra =>
            {
                string proveedor = compra.Encabezado?.Nombre_Proveedor?.ToLower() ?? "";
                string fecha = compra.Encabezado?.Fecha.ToString("yyyy-MM-dd") ?? "";
                string cantidad = compra.Detalles?.Count.ToString() ?? "0";

                string conjunto = $"{proveedor} {fecha} {cantidad}";

                return palabras.All(p => conjunto.Contains(p));
            }).ToList();

            ComprasResumen.Clear();
            foreach (var compra in resultados)
            {
                ComprasResumen.Add(compra);
            }

            ActualizarResumenUI();
        }



        #endregion
    
        #region Control de ERRORES


        // Métodos de ayuda para mostrar diálogos simples
        private async Task MostrarError(string mensaje)
        {
            var dialogo = new ContentDialog
            {
                Title = "Error",
                Content = mensaje,
                CloseButtonText = "OK",
                XamlRoot = this.XamlRoot
            };
            await dialogo.ShowAsync();
        }

        private async Task MostrarInfo(string mensaje)
        {
            var dialogo = new ContentDialog
            {
                Title = "Información",
                Content = mensaje,
                CloseButtonText = "OK",
                XamlRoot = this.XamlRoot
            };
            await dialogo.ShowAsync();
        }


        #endregion


       

        #region Funciones Extractor de datos



        #endregion

       
    }
}


