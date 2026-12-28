using biblioteca.Model;
using biblioteca.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Threading.Tasks;

namespace biblioteca.ViewModel.ShellPages
{
    public partial class BooksViewModel : ObservableObject
    {
        private ShellViewModel shellViewModel;
        private ConnectionDatabaseService connection;
        private CancellationTokenSource? _toastCts;

        public ObservableCollection<Book> Books { get; } = new();

        [ObservableProperty] private bool _isToastVisible;
        [ObservableProperty] private string _searchText = string.Empty;
        [ObservableProperty] private string _pageMessage = string.Empty;
        [ObservableProperty] private Book? _selectedBook;
        [ObservableProperty] private Book? _editingBook;
        [ObservableProperty] private bool _isFormOpen;
        [ObservableProperty] private bool _showInactive;
        [ObservableProperty] private string _errorMessage = string.Empty; 
        [ObservableProperty] private int _activeBooksCount;
        [ObservableProperty] private int _availableBooksCount;
        [ObservableProperty] private int _borrowedBooksCount;
        [ObservableProperty] private int _inactiveBooksCount;
        [ObservableProperty] private int _totalBooksCount;


        public BooksViewModel(ShellViewModel shell)
        {
            shellViewModel = shell;
            connection = App.ServiceProvider.GetRequiredService<ConnectionDatabaseService>();
            _ = LoadBooks();
        }


        partial void OnShowInactiveChanged(bool value)
        {
            _ = LoadBooks();
        }

        private async Task LoadBooks()
        {
            try {
                var books = await connection.GetBooks(SearchText, !ShowInactive);
                (ActiveBooksCount, InactiveBooksCount, AvailableBooksCount, BorrowedBooksCount) = await connection.GetBookCounts();
                TotalBooksCount = ActiveBooksCount + InactiveBooksCount;

                Books.Clear();
                foreach (var b in books) {
                    Books.Add(b);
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
        private async Task ToggleActive()
        {
            if (SelectedBook == null) {
                return;
            }

            PageMessage = string.Empty;
            bool newState = !SelectedBook.Active;

            try {
                bool ok = await connection.SetBookActive(SelectedBook.ID, newState);

                if (!ok) {
                    PageMessage = "Este livro tem exemplares emprestados.";
                    return;
                }

                await LoadBooks();
            }
            catch (Exception ex) {
                Debug.WriteLine(ex);
                PageMessage = "Erro ao alterar o estado do livro.";
            }
        }

        [RelayCommand]
        private async Task Search()
        {
            await LoadBooks();
        }

        [RelayCommand]
        private void AddBook()
        {
            EditingBook = new Book { Copies = 1 };
            ErrorMessage = string.Empty;
            IsFormOpen = true;
        }

        [RelayCommand]
        private void EditBook()
        {
            if (SelectedBook == null) {
                return;
            }

            EditingBook = Copy(SelectedBook);
            ErrorMessage = string.Empty;
            IsFormOpen = true;
        }

        [RelayCommand]
        private void Cancel()
        {
            IsFormOpen = false;
            EditingBook = null;
            ErrorMessage = string.Empty;
        }

        [RelayCommand]
        private async Task Save()
        {
            if (EditingBook == null) {
                return;
            }

            if (string.IsNullOrWhiteSpace(EditingBook.Title) ||
                string.IsNullOrWhiteSpace(EditingBook.Author) ||
                string.IsNullOrWhiteSpace(EditingBook.Isbn)) {
                ErrorMessage = "Preenche o título, o autor e o Isbn.";
                return;
            }

            if (EditingBook.Copies < 1) {
                ErrorMessage = "O livro tem de ter pelo menos 1 exemplar.";
                return;
            }

            try {
                if (EditingBook.ID == 0) {
                    await connection.CreateBook(EditingBook);
                }
                else {
                    bool ok = await connection.UpdateBook(EditingBook);
                    if (!ok) {
                        ErrorMessage = "Há mais exemplares emprestados do que o número indicado.";
                        return;
                    }
                }

                IsFormOpen = false;
                EditingBook = null;
                ErrorMessage = string.Empty;
                await LoadBooks();
            }
            catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation) {
                ErrorMessage = "Já existe um livro com este Isbn.";
            }
            catch (Exception ex) {
                Debug.WriteLine(ex);
                ErrorMessage = "Erro ao guardar o livro.";
            }
        }


        [RelayCommand]
        private async Task DeactivateBook()
        {
            if (SelectedBook == null) {
                return;
            }

            try {
                await connection.SetBookActive(SelectedBook.ID, false);
                await LoadBooks();
            }
            catch (Exception ex) {
                Debug.WriteLine(ex);
            }
        }

        private static Book Copy(Book b)
        {
            return new Book
            {
                ID = b.ID,
                Title = b.Title,
                Author = b.Author,
                Category = b.Category,
                Edition = b.Edition,
                Volume = b.Volume,
                Isbn = b.Isbn,
                PublishedAt = b.PublishedAt,
                Copies = b.Copies,
                AvailableCopies = b.AvailableCopies
            };
        }
    }
}