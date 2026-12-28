using biblioteca.Model;
using biblioteca.Services;
using biblioteca.ViewModel.ShellPages;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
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
    public partial class ShellViewModel : ObservableObject
    {
        [ObservableProperty] private object? _currentView = new();
        public User? CurrentUser { get; }
        public bool IsAdmin => CurrentUser?.Perfil == "admin";

        public ShellViewModel()
        {
            CurrentView = new DashboardViewModel(this);
            CurrentUser = App.ServiceProvider.GetRequiredService<SessionService>().CurrentUser;


        }

        [RelayCommand]
        private void OpenBooks()
        {
            CurrentView = new BooksViewModel(this);
        }
        [RelayCommand]
        private void OpenDashboard()
        {
            CurrentView = new DashboardViewModel(this);
        }
        [RelayCommand]
        private void OpenLoans()
        {
            CurrentView = new LoansViewModel(this);
        }
        [RelayCommand]
        private void OpenMembers()
        {
            CurrentView = new MembersViewModel(this);
        }
    }
}