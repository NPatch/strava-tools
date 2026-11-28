namespace Spectre.Console;

internal class AccessibleListPromptTree<T>
    where T : notnull
{
    private readonly List<AccessibleListPromptItem<T>> _roots;
    private readonly IEqualityComparer<T> _comparer;
    private List<AccessibleListPromptItem<T>> _flat_list;

    public AccessibleListPromptTree(IEqualityComparer<T> comparer)
    {
        _roots = [];
        _comparer = comparer ?? throw new ArgumentNullException(nameof(comparer));
        _flat_list = new List<AccessibleListPromptItem<T>>();
    }

    public AccessibleListPromptItem<T>? Find(T item)
    {
        var stack = new Stack<AccessibleListPromptItem<T>>(_roots);
        while (stack.Count > 0)
        {
            var current = stack.Pop();
            if (_comparer.Equals(item, current.Data))
            {
                return current;
            }

            stack.PushRange(current.Children);
        }

        return null;
    }

    public int? IndexOf(T item)
    {
        var index = 0;
        foreach (var node in Traverse())
        {
            if (_comparer.Equals(item, node.Data))
            {
                return index;
            }

            index++;
        }

        return null;
    }

    public void Add(AccessibleListPromptItem<T> node)
    {
        _roots.Add(node);
    }

    public void CommitItems()
    {
        _flat_list = Traverse().ToList();
    }

    public IEnumerable<AccessibleListPromptItem<T>> Traverse()
    {
        foreach (var root in _roots)
        {
            var stack = new Stack<AccessibleListPromptItem<T>>();
            stack.Push(root);

            while (stack.Count > 0)
            {
                var current = stack.Pop();
                yield return current;

                foreach (var child in current.Children.ReverseEnumerable())
                {
                    stack.Push(child);
                }
            }
        }
    }

    public List<AccessibleListPromptItem<T>> Nodes => (_flat_list.Count() > 0) ? _flat_list : Traverse().ToList();

    // Indexer declaration
    public T this[int index]
    {
        get {
            return Nodes[index].Data;
        }
    }
}