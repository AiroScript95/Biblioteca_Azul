using biblioteca.Model;
using biblioteca.Helpers;
using biblioteca.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Threading.Tasks;
using static biblioteca.Services.ConnectionDatabaseService;

namespace biblioteca.ViewModel.ShellPages
{
    public partial class LoansViewModel : ObservableObject
    {
        private ShellViewModel shellViewModel;
        private ConnectionDatabaseService connection;
        private CancellationTokenSource? _toastCts;

        public ObservableCollection<Loan> Loans { get; } = new();
        public ObservableCollection<Book> AvailableBooks { get; } = new();
        public ObservableCollection<Member> ActiveMembers { get; } = new();


        [ObservableProperty] private bool _isToastVisible;
        [ObservableProperty] private string _searchText = string.Empty;
        [ObservableProperty] private Loan? _selectedLoan; 
        [ObservableProperty] private int _filterIndex;


        [ObservableProperty] private bool _isFormOpen;
        [ObservableProperty] private Book? _formBook;
        [ObservableProperty] private Member? _formMember;
        [ObservableProperty] private int _days = 14;
        [ObservableProperty] private string _errorMessage = string.Empty;
        [ObservableProperty] private string _pageMessage = string.Empty;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(OpenPercent))]
        private int _openLoansCount;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(OverduePercent))]
        private int _overdueLoansCount;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(ReturnedPercent))]
        private int _returnedLoansCount;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(DueSoonPercent))]
        private int _dueSoonLoansCount;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(OpenPercent))]
        [NotifyPropertyChangedFor(nameof(OverduePercent))]
        [NotifyPropertyChangedFor(nameof(ReturnedPercent))]
        [NotifyPropertyChangedFor(nameof(DueSoonPercent))]
        private int _totalLoansCount;

        public int OpenPercent => Utils.Percent(OpenLoansCount, TotalLoansCount);
        public int OverduePercent => Utils.Percent(OverdueLoansCount, TotalLoansCount);
        public int ReturnedPercent => Utils.Percent(ReturnedLoansCount, TotalLoansCount);
        public int DueSoonPercent => Utils.Percent(DueSoonLoansCount, TotalLoansCount);

        public LoansViewModel(ShellViewModel shell)
        {
            shellViewModel = shell;
            connection = App.ServiceProvider.GetRequiredService<ConnectionDatabaseService>();
            _ = LoadLoans();
        }


        // AJUSTA esta linha ao teu SessionService (nome da propriedade do utilizador com sessão)
        private static int GetCurrentUserId()
        {
            return App.ServiceProvider.GetRequiredService<SessionService>().CurrentUser!.Id;
        }

        partial void OnFilterIndexChanged(int value)
        {
            _ = LoadLoans();
        }

        private async Task LoadLoans()
        {
            try {
                var loans = await connection.GetLoans(SearchText, (LoanFilter)FilterIndex);
                (OpenLoansCount, OverdueLoansCount, ReturnedLoansCount, DueSoonLoansCount) = await connection.GetLoanCounts();
                TotalLoansCount = OpenLoansCount + ReturnedLoansCount;

                Loans.Clear();
                foreach (var l in loans) {
                    Loans.Add(l);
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
            await LoadLoans();
        }

        [RelayCommand]
        private async Task NewLoan()
        {
            PageMessage = string.Empty;

            try {
                var books = await connection.GetBooks();
                var members = await connection.GetMembers();

                AvailableBooks.Clear();
                foreach (var b in books) {
                    if (b.IsAvailable) {
                        AvailableBooks.Add(b);
                    }
                }

                ActiveMembers.Clear();
                foreach (var m in members) {
                    ActiveMembers.Add(m);
                }

                FormBook = null;
                FormMember = null;
                Days = 14;
                ErrorMessage = string.Empty;
                IsFormOpen = true;
            }
            catch (Exception ex) {
                Debug.WriteLine(ex);
                PageMessage = "Erro ao abrir o formulário.";
            }
        }

        [RelayCommand]
        private void CancelForm()
        {
            IsFormOpen = false;
            ErrorMessage = string.Empty;
        }

        [RelayCommand]
        private async Task SaveLoan()
        {
            if (FormBook == null || FormMember == null) {
                ErrorMessage = "Escolhe o livro e o membro.";
                return;
            }

            if (Days < 1) {
                ErrorMessage = "O prazo tem de ser de pelo menos 1 dia.";
                return;
            }

            try {
                var result = await connection.CreateLoan(FormBook.ID, FormMember.ID, GetCurrentUserId(), Days);

                switch (result) {
                    case LoanResult.Ok:
                        IsFormOpen = false;
                        ErrorMessage = string.Empty;
                        await LoadLoans();
                        break;
                    case LoanResult.BookUnavailable:
                        ErrorMessage = "Já não há exemplares disponíveis deste livro.";
                        break;
                    case LoanResult.MemberInactive:
                        ErrorMessage = "Este membro está desativado.";
                        break;
                }
            }
            catch (Exception ex) {
                Debug.WriteLine(ex);
                ErrorMessage = "Erro ao registar o empréstimo.";
            }
        }

        [RelayCommand]
        private async Task ReturnLoan()
        {
            if (SelectedLoan == null) {
                return;
            }

            PageMessage = string.Empty;

            if (SelectedLoan.IsReturned) {

                try {
                    bool ok = await connection.UndoReturnLoan(SelectedLoan.ID);

                    if (!ok) {
                        PageMessage = "Este empréstimo já foi devolvido.";
                        return;
                    }

                    await LoadLoans();
                }
                catch (Exception ex) {
                    Debug.WriteLine(ex);
                    PageMessage = "Erro ao reverter a devolução.";
                }

                return;
            }

            try {
                bool ok = await connection.ReturnLoan(SelectedLoan.ID);

                if (!ok) {
                    PageMessage = "Não foi possível registar a devolução.";
                    return;
                }

                await LoadLoans();
            }
            catch (Exception ex) {
                Debug.WriteLine(ex);
                PageMessage = "Erro ao registar a devolução.";
            }
        }
    }
}