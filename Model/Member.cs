using CommunityToolkit.Mvvm.ComponentModel;

namespace biblioteca.Model
{
    public partial class Member : ObservableObject
    {
        public int ID {
            get; set;
        }

        [ObservableProperty] private string _name = string.Empty;
        [ObservableProperty] private string _email = string.Empty;
        [ObservableProperty] private string _phone = string.Empty;
        [ObservableProperty] private bool _active = true;
    }
}