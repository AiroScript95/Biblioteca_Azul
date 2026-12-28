using biblioteca.Model;
using biblioteca.Services;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace biblioteca.ViewModel
{
    public partial class LoadingViewModel : INotifyPropertyChanged
    {
        private ConnectionDatabaseService _cndb;
        private SettingsService _settingsService;
        private LoginService _loginService;
        private SessionService _sessionService;

        public event Action<string>? Faild;
        public event Action? finished;

        private bool _faildConnection = false;
        public bool FaildConnection {
            get => _faildConnection; set {
                _faildConnection = value;
                OnPropertyChanged();
            }
        }
        private bool _showLoginModal = false;
        public bool ShowLoginModal {
            get => _showLoginModal;
            set {
                _showLoginModal = value;
                OnPropertyChanged();
            }
        }
        private bool _verficationFaild = false;
        public bool VerificationFaild {
            get => _verficationFaild;
            set {
                _verficationFaild = value;
                OnPropertyChanged();
            }
        }
        private string _email = string.Empty;
        public string Email {
            get => _email;
            set {
                _email = value;
                OnPropertyChanged();
            }
        }

        private string _password = string.Empty;
        public string Password {
            get => _password;
            set {
                _password = value;
                OnPropertyChanged();
            }
        }
        private bool _showInvalidCredentials = false;
        public bool ShowInvalidCredentials {
            get => _showInvalidCredentials;
            set {
                _showInvalidCredentials = value;
                OnPropertyChanged();
            }
        }
        private bool _showEmptyFields = false;
        public bool ShowEmptyFields {
            get => _showEmptyFields;
            set {
                _showEmptyFields = value;
                OnPropertyChanged();
            }
        }

        private bool _showloading = false;
        public bool ShowLoading {
            get => _showloading;
            set {
                _showloading = value;
            }
        }


        public LoadingViewModel()
        {
            _cndb = App.ServiceProvider.GetRequiredService<ConnectionDatabaseService>();
            _settingsService = App.ServiceProvider.GetRequiredService<SettingsService>();
            _loginService = App.ServiceProvider.GetRequiredService<LoginService>();
            _sessionService = App.ServiceProvider.GetRequiredService<SessionService>();
            Settings settings = _settingsService.LoadSettings();
            if (!string.IsNullOrEmpty(settings.ThemeMode)) {
                ( (App)Application.Current ).ChangeTheme(settings.ThemeMode);
            }
            _ = Load();
        }

        private async Task Load()
        {
            try {
                await Task.Run(() =>
                {
                    Settings settings = _settingsService.LoadSettings();
                    _settingsService.SaveSettings(settings);

                });
                await _cndb.InitializeDatabase();
                if (!await _cndb.ExisteAlgumUtilizador()) {
                    var (hash, salt) = LoginService.CriarHash("1234");
                    await _cndb.CreateUser("Admin", "admin@biblioteca.com", "admin", hash, salt);
                }
            }
            catch (Exception ex) {
                Debug.WriteLine(ex);
                FaildConnection = true;
                Faild?.Invoke(ex.InnerException?.Message ?? ex.Message);
                return;
            }
            await Task.Delay(1500);
            ShowLoginModal = true;
        }

        [RelayCommand]
        private async Task LoginConfirm()
        {
            Debug.WriteLine($"Email:{Email},Password:{Password}");
            if (string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(Password)) {
                ShowEmptyFields = true;
                return;
            }
            if (!string.IsNullOrWhiteSpace(Email) && !string.IsNullOrWhiteSpace(Password)) {
                ShowEmptyFields = false;
                ShowInvalidCredentials = false;
                var user = await _loginService.Login(Email, Password);
                if (user != null) {
                    _sessionService.SetUser(user);
                    ShowLoginModal = false;
                    ShowLoading = true;
                    await Task.Delay(1000);
                    ShowLoading = false;
                    finished?.Invoke();
                }
                else {
                    ShowInvalidCredentials = true;
                }
            }
        }


        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string propertyName = "")
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}