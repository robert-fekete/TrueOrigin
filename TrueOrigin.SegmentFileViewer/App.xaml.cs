using CsvViewer;
using System.IO;
using System.Linq;
using System.Windows;

namespace TrueOrigin.SegmentFileViewer
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            string? filePath = e.Args.FirstOrDefault();
            var mainWindow = new MainWindow();

            if (!string.IsNullOrEmpty(filePath) && File.Exists(filePath))
            {
                mainWindow.LoadFile(filePath); // You'll need to implement this
            }

            mainWindow.Show();
        }
    }
}
