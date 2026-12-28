using biblioteca.ViewModel;
using Microsoft.Extensions.DependencyInjection;
using System.Configuration;
using System.Data;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Globalization;
using System.Diagnostics;
using System.IO;
using biblioteca.Services;

namespace biblioteca
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        [LibraryImport("shell32.dll", StringMarshalling = StringMarshalling.Utf16)]
        private static partial int SetCurrentProcessExplicitAppUserModelID(string AppID);

        public event Action? ThemeChanged;

        public static ServiceProvider ServiceProvider { get; private set; } = null!;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            _ = SetCurrentProcessExplicitAppUserModelID("KyoneMusic");
            RenderOptions.ProcessRenderMode = RenderMode.Default;
            var services = new ServiceCollection();
            services.AddSingleton<ConnectionDatabaseService>();
            services.AddSingleton<LoadingViewModel>();
            services.AddSingleton<SessionService>();
            services.AddSingleton<SettingsService>();
            services.AddSingleton<ShellViewModel>();
            services.AddSingleton<LoginService>();
            services.AddSingleton<MainViewModel>();
            ServiceProvider = services.BuildServiceProvider();

            var mainWindow = new Views.MainWindow
            {
                DataContext = ServiceProvider.GetRequiredService<MainViewModel>()
            };
            mainWindow.Show();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            try {
            }
            catch (Exception ex) { Debug.WriteLine(ex.Message); }
            finally {
                base.OnExit(e);
            }
        }

        public void ChangeTheme(string nomeTema)
        {
            var md = Resources.MergedDictionaries;
            var temaAntigo = md.FirstOrDefault(d => d.Source?.OriginalString.Contains("/Resources/Themes/") == true);
            if (temaAntigo != null)
                md.Remove(temaAntigo);
            md.Add(new ResourceDictionary { Source = new Uri($"/Resources/Themes/{nomeTema}.xaml", UriKind.Relative) });

            ThemeChanged?.Invoke();
        }
    }
}