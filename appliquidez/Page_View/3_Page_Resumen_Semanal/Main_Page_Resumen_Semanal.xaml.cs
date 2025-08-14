using appliquidez.Data_Viewe.A_Rutas;
using appliquidez.Data_Viewe.BD;
using appliquidez.Data_Viewe.Model_View;
using appliquidez.Page_View._1_Page_Apertura;
using Microsoft.Data.Sqlite;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;

namespace appliquidez.Page_View._3_Page_Resumen_Semanal
{
    public sealed partial class Main_Page_Resumen_Semanal : Page
    {

        #region Constructor
        // ✅ ObservableCollection para que ListView se actualice automáticamente
        public ObservableCollection<CompraCompleta> ComprasAgrupadas { get; set; } = new();

        public Main_Page_Resumen_Semanal()
        {
            this.InitializeComponent();


            ListaCompras.ItemsSource = ComprasAgrupadas;

            // En constructor o XAML suscribe ambos eventos:
            FechaDesde.DateChanged += FechaDesdeHasta_DateChanged;
            FechaHasta.DateChanged += FechaDesdeHasta_DateChanged;


            CargarCompras();
        }


        #endregion


        #region Carga de datos calendario
        private void FechaDesdeHasta_DateChanged(CalendarDatePicker sender, CalendarDatePickerDateChangedEventArgs args)
        {
            FiltrarComprasPorRangoFecha();
        }

        private void FiltrarComprasPorRangoFecha()
        {
            DateTime? desde = FechaDesde.Date?.Date;
            DateTime? hasta = FechaHasta.Date?.Date;

            var todasLasCompras = BD_Compra_Proveedor.ObtenerComprasCompletas();

            if (desde == null && hasta == null)
            {
                var agrupadas = AgruparYNormalizarCompras(todasLasCompras);
                ComprasAgrupadas.Clear();
                foreach (var compra in agrupadas)
                    ComprasAgrupadas.Add(compra);
                return;
            }

            if (desde != null && hasta != null && desde > hasta)
            {
                ComprasAgrupadas.Clear();
                return;
            }

            var comprasFiltradas = todasLasCompras.Where(c =>
                (desde == null || c.Encabezado.Fecha.Date >= desde) &&
                (hasta == null || c.Encabezado.Fecha.Date <= hasta))
                .ToList();

            var comprasAgrupadas = AgruparYNormalizarCompras(comprasFiltradas);

            ComprasAgrupadas.Clear();
            foreach (var compra in comprasAgrupadas)
                ComprasAgrupadas.Add(compra);
        }



        private void FechaPicker_DateChanged(CalendarDatePicker sender, CalendarDatePickerDateChangedEventArgs args)
        {
            if (args.NewDate.HasValue)
            {
                DateTime fechaSeleccionada = args.NewDate.Value.Date;
                FiltrarComprasPorFecha(fechaSeleccionada);
            }
        }

        private void FiltrarComprasPorFecha(DateTime fecha)
        {
            Debug.WriteLine($"🔍 Filtrando compras por fecha: {fecha:yyyy-MM-dd}");

            var todasLasCompras = BD_Compra_Proveedor.ObtenerComprasCompletas();

            // Filtrar por fecha exacta
            var comprasFiltradas = todasLasCompras
                .Where(c => c.Encabezado?.Fecha.Date == fecha)
                .ToList();

            var comprasAgrupadas = AgruparYNormalizarCompras(comprasFiltradas);

            ComprasAgrupadas.Clear();
            foreach (var compra in comprasAgrupadas)
            {
                ComprasAgrupadas.Add(compra);
            }
        }


        private void FechaSemana_DateChanged(CalendarDatePicker sender, CalendarDatePickerDateChangedEventArgs args)
        {
            if (args.NewDate.HasValue)
            {
                DateTime fechaSeleccionada = args.NewDate.Value.Date;
                FiltrarComprasPorSemana(fechaSeleccionada);
            }
        }

        private void FiltrarComprasPorSemana(DateTime fecha)
        {
            // Calcular el lunes y domingo de esa semana
            int diasDesdeLunes = ((int)fecha.DayOfWeek + 6) % 7; // DayOfWeek: 0 = Sunday, 1 = Monday...
            DateTime lunes = fecha.AddDays(-diasDesdeLunes).Date;
            DateTime domingo = lunes.AddDays(6).Date;

            Debug.WriteLine($"📅 Semana seleccionada: {lunes:yyyy-MM-dd} a {domingo:yyyy-MM-dd}");

            var todasLasCompras = BD_Compra_Proveedor.ObtenerComprasCompletas();

            var comprasFiltradas = todasLasCompras
                .Where(c => c.Encabezado?.Fecha.Date >= lunes && c.Encabezado?.Fecha.Date <= domingo)
                .ToList();

            var comprasAgrupadas = AgruparYNormalizarCompras(comprasFiltradas);

            ComprasAgrupadas.Clear();
            foreach (var compra in comprasAgrupadas)
            {
                ComprasAgrupadas.Add(compra);
            }
        }


        #endregion


        #region Carga de datos y actulizar datos

        public void Refresss()
        {

            ListaCompras.ItemsSource = ComprasAgrupadas;

            CargarCompras();

           
           

        }

        public void CargarCompras()
        {


            var comprasOriginales = BD_Compra_Proveedor.ObtenerComprasCompletas();
            var comprasAgrupadas = AgruparYNormalizarCompras(comprasOriginales);

            decimal suma_total_semanal = comprasAgrupadas
                .SelectMany(c => c.Detalles)
                .Sum(d => d.PrecioUnitario);



            ComprasAgrupadas.Clear();
            foreach (var compra in comprasAgrupadas)
            {
                ComprasAgrupadas.Add(compra);
            }
        }


        public static List<CompraCompleta> AgruparYNormalizarCompras(List<CompraCompleta> comprasOriginales)
        {
            if (comprasOriginales == null || comprasOriginales.Count == 0)
            {
                return new List<CompraCompleta>();
            }

            // Normalizar NombreProveedor
            foreach (var compra in comprasOriginales)
            {
                if (string.IsNullOrWhiteSpace(compra.NombreProveedor) && compra.Encabezado != null)
                {
                    compra.NombreProveedor = compra.Encabezado.Nombre_Proveedor?.Trim();
                }
            }

            // Agrupar
            var comprasAgrupadas = comprasOriginales
                .Where(c => !string.IsNullOrWhiteSpace(c.NombreProveedor))
                .GroupBy(c => c.NombreProveedor)
                .Select(g =>
                {
                    var primera = g.First();

                    return new CompraCompleta
                    {
                        IdCompra = primera.IdCompra,
                        NombreProveedor = g.Key,
                        Fecha = primera.Fecha,
                        Encabezado = new CompraProveedor
                        {
                            ID = primera.Encabezado?.ID ?? 0,
                            Fecha = primera.Encabezado?.Fecha ?? DateTime.MinValue,
                            ProveedorID = primera.Encabezado?.ProveedorID ?? 0,
                            Nombre_Proveedor = g.Key
                        },
                        Detalles = g
                            .Where(x => x.Detalles != null)
                            .SelectMany(x => x.Detalles)
                            .ToList()
                    };
                })
                .ToList();

            return comprasAgrupadas;


        }

       

        #endregion


        #region Carga de datos



        #endregion













    }
}
