using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace biblioteca.ViewModel
{
    public class MainViewModel : INotifyPropertyChanged
    {
        private object? _currentView;

        public object? CurrentView {
            get => _currentView;
            set {
                _currentView = value;
                OnPropertyChanged();
            }
        }

        public MainViewModel()
        {
            IniciarSessao();
        }

        private void IniciarSessao()
        {

            LoadingViewModel loading = new LoadingViewModel();
            loading.finished += () => CurrentView = App.ServiceProvider.GetRequiredService<ShellViewModel>();
            CurrentView = loading;
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string propertyName = "")
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}