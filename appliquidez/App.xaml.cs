// Espacios de nombres necesarios para diferentes funciones de WinUI y .NET
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.ApplicationModel;
using Windows.ApplicationModel.Activation;
using Windows.Foundation;
using Windows.Foundation.Collections;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;
using Microsoft.UI.Xaml.Shapes;

// Información sobre WinUI y su estructura de proyecto:
// http://aka.ms/winui-project-info

namespace appliquidez
{
    /// <summary>
    /// Clase principal de la aplicación.
    /// Aquí se maneja el ciclo de vida de la app y se inicializan recursos globales.
    /// </summary>
    public partial class App : Application
    {
        /// <summary>
        /// Propiedad estática para acceder a la ventana principal desde cualquier parte del código.
        /// Se inicializa en el método OnLaunched().
        /// </summary>
        public static Window? VentanaPrincipal { get; private set; }

        /// <summary>
        /// Constructor de la clase App.
        /// Inicializa los componentes definidos en App.xaml.
        /// </summary>
        public App()
        {
            this.InitializeComponent();
        }

        
        protected override void OnLaunched(Microsoft.UI.Xaml.LaunchActivatedEventArgs args)
        {
          
            m_window = new MainWindow();

           
            VentanaPrincipal = m_window; // 💡 Esto permite acceder globalmente

           
            m_window.Activate();
        }

      
        public Window? m_window;
    }
}
