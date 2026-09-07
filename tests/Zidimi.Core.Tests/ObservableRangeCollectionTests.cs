using System.Collections.Specialized;
using Zidimi.Core.Mvvm;

namespace Zidimi.Core.Tests;

public sealed class ObservableRangeCollectionTests
{
    [Fact]
    public void AddRange_EmitsSingleResetNotification()
    {
        var collection = new ObservableRangeCollection<int>();
        int notifications = 0;
        NotifyCollectionChangedAction? action = null;
        collection.CollectionChanged += (_, args) =>
        {
            notifications++;
            action = args.Action;
        };

        collection.AddRange([1, 2, 3, 4]);

        Assert.Equal([1, 2, 3, 4], collection);
        Assert.Equal(1, notifications);
        Assert.Equal(NotifyCollectionChangedAction.Reset, action);
    }

    [Fact]
    public void ReplaceAll_ReplacesContentsWithSingleNotification()
    {
        var collection = new ObservableRangeCollection<int> { 1, 2, 3 };
        int notifications = 0;
        collection.CollectionChanged += (_, _) => notifications++;

        collection.ReplaceAll([7, 8]);

        Assert.Equal([7, 8], collection);
        Assert.Equal(1, notifications);
    }
}
