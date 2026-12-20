using System;
using System.Windows;

namespace CyberScrcpy
{
    public static class Program
    {
        [STAThread]
        public static void Main()
        {
            var app = new Application();
            app.ShutdownMode = ShutdownMode.OnMainWindowClose;
            app.DispatcherUnhandledException += delegate(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
            {
                MessageBox.Show("Error inesperado en CyberScrcpy:\n\n" + e.Exception.Message, "CyberScrcpy Error", MessageBoxButton.OK, MessageBoxImage.Error);
                e.Handled = true;
            };

            ThemeEngine.InitializeStyles(app.Resources);
            var win = new MainWindow();
            app.Run(win);
        }
    }
}
