namespace Spectre.Console;

internal sealed class AccessibleListPromptItem<T> : IMultiSelectionItem<T>
    where T : notnull
{
    public T Data { get; }
    public AccessibleListPromptItem<T>? Parent { get; }
    public List<AccessibleListPromptItem<T>> Children { get; }
    public int Depth { get; }
    public bool IsSelected { get; set; }

    public bool IsGroup => Children.Count > 0;

    public AccessibleListPromptItem(T data, AccessibleListPromptItem<T>? parent = null)
    {
        Data = data;
        Parent = parent;
        Children = [];
        Depth = CalculateDepth(parent);
    }

    public IMultiSelectionItem<T> Select()
    {
        IsSelected = true;
        return this;
    }

    public ISelectionItem<T> AddChild(T item)
    {
        var node = new AccessibleListPromptItem<T>(item, this);
        Children.Add(node);
        return node;
    }

    public IEnumerable<AccessibleListPromptItem<T>> Traverse(bool includeSelf)
    {
        var stack = new Stack<AccessibleListPromptItem<T>>();

        if (includeSelf)
        {
            stack.Push(this);
        }
        else
        {
            foreach (var child in Children)
            {
                stack.Push(child);
            }
        }

        while (stack.Count > 0)
        {
            var current = stack.Pop();
            yield return current;

            if (current.Children.Count > 0)
            {
                foreach (var child in current.Children.ReverseEnumerable())
                {
                    stack.Push(child);
                }
            }
        }
    }

    private static int CalculateDepth(AccessibleListPromptItem<T>? parent)
    {
        var level = 0;
        while (parent != null)
        {
            level++;
            parent = parent.Parent;
        }

        return level;
    }
}