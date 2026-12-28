using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;

namespace KyoneMusic.Services
{
    public sealed class ObservableRangeCollection<T> : ObservableCollection<T>
    {
        public void Replace_All(IEnumerable<T> items)
        {
            List<T> newItems = items.ToList();

            CheckReentrancy();
            Items.Clear();

            foreach (T item in newItems)
                Items.Add(item);

            OnPropertyChanged(new PropertyChangedEventArgs(nameof(Count)));
            OnPropertyChanged(new PropertyChangedEventArgs("Item[]"));
            OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
        }
    }
}