using System.Collections.ObjectModel;
using System.Collections.Specialized;

namespace Zidimi.Core.Mvvm;

/// <summary>
/// ObservableCollection with batched updates. A batch emits one Reset notification instead of
/// one CollectionChanged event per item, which substantially reduces WPF layout/binding churn.
/// </summary>
public class ObservableRangeCollection<T> : ObservableCollection<T>
{
    public void AddRange(IEnumerable<T> items)
    {
#if NETFRAMEWORK
        if (items is null) throw new ArgumentNullException(nameof(items));
#else
        if (items is null) throw new ArgumentNullException(nameof(items));
#endif

        var added = ReferenceEquals(items, this)
            ? items.ToArray()
            : items as ICollection<T> ?? items.ToArray();
        if (added.Count == 0) return;

        CheckReentrancy();
        foreach (var item in added)
            Items.Add(item);

        OnPropertyChanged(new System.ComponentModel.PropertyChangedEventArgs(nameof(Count)));
        OnPropertyChanged(new System.ComponentModel.PropertyChangedEventArgs("Item[]"));
        OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
    }

    public void ReplaceAll(IEnumerable<T> items)
    {
#if NETFRAMEWORK
        if (items is null) throw new ArgumentNullException(nameof(items));
#else
        if (items is null) throw new ArgumentNullException(nameof(items));
#endif
        var replacement = ReferenceEquals(items, this)
            ? items.ToArray()
            : items as ICollection<T> ?? items.ToArray();

        CheckReentrancy();
        Items.Clear();
        foreach (var item in replacement)
            Items.Add(item);

        OnPropertyChanged(new System.ComponentModel.PropertyChangedEventArgs(nameof(Count)));
        OnPropertyChanged(new System.ComponentModel.PropertyChangedEventArgs("Item[]"));
        OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
    }
}
