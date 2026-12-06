using System.Collections.ObjectModel;

namespace LisbergThreads.Studio.ViewModels;

internal static class CollectionSync
{
    // Updates a shown list in place instead of clearing it, so the scroll position survives a reload
    // and unchanged rows (and their images) are not redrawn.
    public static void Sync<T>(ObservableCollection<T> target, IReadOnlyList<T> source,
        IEqualityComparer<T>? comparer = null)
    {
        comparer ??= EqualityComparer<T>.Default;
        for (var i = 0; i < source.Count; i++)
        {
            if (i >= target.Count) target.Add(source[i]);
            else if (!comparer.Equals(target[i], source[i])) target[i] = source[i];
        }
        while (target.Count > source.Count) target.RemoveAt(target.Count - 1);
    }
}
