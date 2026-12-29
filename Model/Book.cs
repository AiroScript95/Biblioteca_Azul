using CommunityToolkit.Mvvm.ComponentModel;
using System;

namespace biblioteca.Model
{
    public partial class Book : ObservableObject
    {
        public int ID {
            get; set;
        }
        public int? ThemeID { get; set; }

        [ObservableProperty] private int _edition;
        [ObservableProperty] private int _volume;
        [ObservableProperty] private string _title = string.Empty;
        [ObservableProperty] private string _author = string.Empty;
        [ObservableProperty] private string _themeName = string.Empty;
        [ObservableProperty] private string _category = string.Empty;
        [ObservableProperty] private string _isbn = string.Empty;
        [ObservableProperty] private DateTime? _publishedAt;
        [ObservableProperty] private int _copies; 
        [ObservableProperty] private bool _active = true;
        [ObservableProperty] private bool _showInactive;
        [ObservableProperty] private string _pageMessage = string.Empty;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsAvailable))]
        private int _availableCopies;

        public bool IsAvailable => AvailableCopies > 0;
    }
}