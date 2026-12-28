using biblioteca.Model;
using biblioteca.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Threading.Tasks;

namespace biblioteca.ViewModel.ShellPages
{
    public partial class MembersViewModel : ObservableObject
    {
        private ShellViewModel shellViewModel;
        private ConnectionDatabaseService connection; 
        private CancellationTokenSource? _toastCts;

        public ObservableCollection<Member> Members { get; } = new();

        [ObservableProperty] private bool _isToastVisible;
        [ObservableProperty] private string _searchText = string.Empty;
        [ObservableProperty] private bool _showInactive;
        [ObservableProperty] private Member? _selectedMember;
        [ObservableProperty] private Member? _editingMember;
        [ObservableProperty] private bool _isFormOpen;
        [ObservableProperty] private string _errorMessage = string.Empty;
        [ObservableProperty] private string _pageMessage = string.Empty;

        public MembersViewModel(ShellViewModel shell)
        {
            shellViewModel = shell;
            connection = App.ServiceProvider.GetRequiredService<ConnectionDatabaseService>();
            _ = LoadMembers();
        }

        // corre sempre que ShowInactive muda (gerado pelo toolkit)
        partial void OnShowInactiveChanged(bool value)
        {
            _ = LoadMembers();
        }

        private async Task LoadMembers()
        {
            try {
                var members = await connection.GetMembers(SearchText, !ShowInactive);

                Members.Clear();
                foreach (var m in members) {
                    Members.Add(m);
                }
            }
            catch (Exception ex) {
                Debug.WriteLine(ex);
            }
        }

        partial void OnPageMessageChanged(string value)
        {
            _toastCts?.Cancel();

            if (string.IsNullOrEmpty(value)) {
                IsToastVisible = false;
            }
            else {
                IsToastVisible = true;
                _toastCts = new CancellationTokenSource();
                _ = HideMessageAsync(_toastCts.Token);
            }
        }

        private async Task HideMessageAsync(CancellationToken token)
        {
            try {
                await Task.Delay(3000, token);
                IsToastVisible = false;
                await Task.Delay(300, token); // espera o fade terminar
                PageMessage = "";
            }
            catch (TaskCanceledException) {
            }
        }

        [RelayCommand]
        private async Task Search()
        {
            PageMessage = string.Empty;
            await LoadMembers();
        }

        [RelayCommand]
        private void AddMember()
        {
            EditingMember = new Member();
            ErrorMessage = string.Empty;
            IsFormOpen = true;
        }

        [RelayCommand]
        private void EditMember()
        {
            if (SelectedMember == null) {
                return;
            }

            EditingMember = Copy(SelectedMember);
            ErrorMessage = string.Empty;
            IsFormOpen = true;
        }

        [RelayCommand]
        private void Cancel()
        {
            IsFormOpen = false;
            EditingMember = null;
            ErrorMessage = string.Empty;
        }

        [RelayCommand]
        private async Task Save()
        {
            if (EditingMember == null) {
                return;
            }

            if (string.IsNullOrWhiteSpace(EditingMember.Name)) {
                ErrorMessage = "Preenche o nome.";
                return;
            }

            if (!string.IsNullOrWhiteSpace(EditingMember.Email) && !EditingMember.Email.Contains('@')) {
                ErrorMessage = "O email não é válido.";
                return;
            }

            try {
                if (EditingMember.ID == 0) {
                    await connection.CreateMember(EditingMember);
                }
                else {
                    await connection.UpdateMember(EditingMember);
                }

                IsFormOpen = false;
                EditingMember = null;
                ErrorMessage = string.Empty;
                await LoadMembers();
            }
            catch (Exception ex) {
                Debug.WriteLine(ex);
                ErrorMessage = "Erro ao guardar o membro.";
            }
        }

        [RelayCommand]
        private async Task ToggleActive()
        {
            if (SelectedMember == null) {
                return;
            }

            PageMessage = string.Empty;
            bool newState = !SelectedMember.Active;

            try {
                bool ok = await connection.SetMemberActive(SelectedMember.ID, newState);

                if (!ok) {
                    PageMessage = "Este membro tem empréstimos por devolver.";
                    return;
                }

                await LoadMembers();
            }
            catch (Exception ex) {
                Debug.WriteLine(ex);
                PageMessage = "Erro ao alterar o estado do membro.";
            }
        }

        private static Member Copy(Member m)
        {
            return new Member
            {
                ID = m.ID,
                Name = m.Name,
                Email = m.Email,
                Phone = m.Phone,
                Active = m.Active
            };
        }
    }
}