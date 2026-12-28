using KyoneMusic.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace biblioteca.Views
{
    /// <summary>
    /// Interação lógica para LoadingScreen.xam
    /// </summary>
    public partial class LoadingScreen : UserControl
    {
        private Window? _window;
        private bool _titleBarAplicada;
        public LoadingScreen()
        {
            InitializeComponent();

            Loaded += LoadingScreen_Loaded;
            Unloaded += LoadingScreen_Unloaded;
        }

        private void LoadingScreen_Loaded(object sender, RoutedEventArgs e)
        {
            Focus();

            _window = Window.GetWindow(this);
            if (_window == null)
                return;

            _window.StateChanged += Window_StateChanged;

            if (!_titleBarAplicada) {
                CustomTitleBar.Apply(_window, MinimizeButton, MaximizeButton, CloseButton);
                _titleBarAplicada = true;
            }

            AtualizarIconeMaximizar();
        }

        private void LoadingScreen_Unloaded(object sender, RoutedEventArgs e)
        {
            if (_window != null) {
                _window.StateChanged -= Window_StateChanged;
            }
        }

        private void Window_StateChanged(object? sender, EventArgs e)
        {
            AtualizarIconeMaximizar();
        }

        private void AtualizarIconeMaximizar()
        {
            MaximizeButton.Content = _window?.WindowState == WindowState.Maximized
                ? "\uE923"
                : "\uE922";
        }

        private void Minimize_Click(object sender, RoutedEventArgs e) => SystemCommands.MinimizeWindow(_window);

        private void Maximize_Click(object sender, RoutedEventArgs e)
        {
            if (_window == null)
                return;

            if (_window.WindowState == WindowState.Maximized)
                SystemCommands.RestoreWindow(_window);
            else
                SystemCommands.MaximizeWindow(_window);
        }

        private void Close_Click(object sender, RoutedEventArgs e) => SystemCommands.CloseWindow(_window);
    }
}

