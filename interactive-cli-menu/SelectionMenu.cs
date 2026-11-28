using Spectre.Console;
using Spectre.Console.Rendering;

namespace Spectre.Console;


// Renders a highlighted list. Holds its own index; the host loop moves it.
public class SelectionMenu<T> : IRenderable where T : notnull
{
    private readonly AccessibleListPromptTree<T> _tree;

    public int Index { get; private set; }
    public T Selected => _tree[Index];

    /// <summary>
    /// Gets or sets the style of a disabled choice.
    /// </summary>
    public Style? DisabledStyle { get; set; }
    
    /// <summary>
    /// Gets or sets the highlight style of the selected choice.
    /// </summary>
    public Style? HighlightStyle { get; set; } = Style.Plain;

    /// <summary>
    /// Gets or sets a value indicating whether the selection should wrap around when reaching the edge.
    /// Defaults to <c>false</c>.
    /// </summary>
    public bool WrapAround { get; set; } = false;

    /// <summary>
    /// Gets or sets a Func that will be triggered if Cancel is triggered by the 'ESC' key.
    /// </summary>
    public Func<T>? CancelResult { get; set; }

    /// <summary>
    /// Gets or sets the converter to get the display string for a choice. By default
    /// the corresponding <see cref="TypeConverter"/> is used.
    /// </summary>
    public Func<T, string> Converter { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether or not search is enabled.
    /// </summary>
    public bool SearchEnabled { get; set; }

    /// <summary>
    /// Gets or sets the style of highlighted search matches.
    /// </summary>
    public Style SearchHighlightStyle { get; set; } = new Style(foreground: Color.Default, background: Color.Yellow, Decoration.Bold);

    /// <summary>
    /// Gets or sets the text that will be displayed when no search text has been entered.
    /// </summary>
    public string? SearchPlaceholderText { get; set; }

    public string SearchText { get; set; } = "";

    /// <summary>
    /// Gets or sets the text that instructs the user of how to select items.
    /// </summary>
    public string? InstructionsText { get; set; }


    /// <summary>
    /// Gets or sets the selection mode.
    /// Defaults to <see cref="SelectionMode.Leaf"/>.
    /// </summary>
    public SelectionMode Mode { get; set; } = SelectionMode.Leaf;

    public SelectionMenu(IEqualityComparer<T>? comparer = null)
    {
        _tree = new AccessibleListPromptTree<T>(comparer ?? EqualityComparer<T>.Default);
        Converter = AccessibleTypeConverterHelper.ConvertToString;
        HighlightStyle = Color.Yellow;
    }

    /// <summary>
    /// Adds a choice.
    /// </summary>
    /// <param name="item">The item to add.</param>
    /// <returns>A <see cref="ISelectionItem{T}"/> so that multiple calls can be chained.</returns>
    public ISelectionItem<T> AddChoice(T item)
    {
        var node = new AccessibleListPromptItem<T>(item);
        _tree.Add(node);
        return node;
    }

    public SelectionMenu<T> CommitChoices()
    {
        _tree.CommitItems();
        return this;
    }

    public void Move(int delta)
    {
        int count = _tree.Traverse().Count();
        if (WrapAround)
        {
            Index = (Index + delta % count + count) % count;
        }
        else
        {
            Index = int.Clamp(Index + delta, 0, count-1);
        }
            
    }

    public void Search(ConsoleKeyInfo keyInfo)
    {
        if (SearchEnabled)
        {
            int index = Index;
            string search = SearchText!;
            List<AccessibleListPromptItem<T>> nodes = _tree.Nodes;

            // If is text input, append to search filter
            if (!char.IsControl(keyInfo.KeyChar))
            {
                search = SearchText + keyInfo.KeyChar;

                var item = nodes.FirstOrDefault(x =>
                    Converter.Invoke(x.Data).Contains(search, StringComparison.OrdinalIgnoreCase)
                    && (!x.IsGroup || Mode != SelectionMode.Leaf));

                if (item != null)
                {
                    index = nodes.IndexOf(item);
                }
            }

            if (keyInfo.Key == ConsoleKey.Backspace)
            {
                if (search.Length > 0)
                {
                    search = search.Substring(0, search.Length - 1);
                }

                var item = nodes.FirstOrDefault(x =>
                    Converter.Invoke(x.Data).Contains(search, StringComparison.OrdinalIgnoreCase) &&
                    (!x.IsGroup || Mode != SelectionMode.Leaf));

                if (item != null)
                {
                    index = nodes.IndexOf(item);
                }
            }

            if (keyInfo.Key == ConsoleKey.Tab && !string.IsNullOrEmpty(SearchText))
            {
                var matches = nodes.Select((item, i) => new { Item = item, Index = i })
                    .Where(x =>
                        Converter.Invoke(x.Item.Data).Contains(search, StringComparison.OrdinalIgnoreCase) &&
                        (!x.Item.IsGroup || Mode != SelectionMode.Leaf))
                    .Select(x => x.Index)
                    .ToList();

                if (matches.Count > 0)
                {
                    var matchIndex = matches.IndexOf(Index);

                    if (matchIndex == -1)
                    {
                        index = matches[0];
                    }
                    else
                    {
                        var nextMatchIndex = (matchIndex + 1) % matches.Count;
                        index = matches[nextMatchIndex];
                    }
                }
            }

            int item_count = nodes.Count();

            int count = _tree.Traverse().Count();
            if (WrapAround)
            {
                index = (count + index % count + count) % count;
            }
            else
            {
                index = int.Clamp(index, 0, count - 1);
            }

            if (index != Index || SearchText != search)
            {
                Index = index;
                SearchText = search;
            }
        }
    }

    public Measurement Measure(RenderOptions options, int maxWidth) =>
        ((IRenderable)BuildRows()).Measure(options, maxWidth);

    public IEnumerable<Segment> Render(RenderOptions options, int maxWidth) => ((IRenderable)BuildRows()).Render(options, maxWidth);

    public IRenderable GetSearchMarkup()
    {
        return new Markup(SearchText.Length > 0
                                ? string.Format(AccessibleListPromptConstants.SearchMarkupFormat, SearchText.EscapeMarkup())
                                : SearchPlaceholderText ?? AccessibleListPromptConstants.SearchPlaceholderMarkup);
    }

    private Rows BuildRows()
    {
        var rows = _tree.Traverse().Select((item, i) =>
        {
            bool current = i == Index;
            var prompt = i == Index ? AccessibleListPromptConstants.Arrow : new string(' ', AccessibleListPromptConstants.Arrow.Length);
            var style = item.IsGroup && Mode == SelectionMode.Leaf
                ? DisabledStyle
                : current ? HighlightStyle : Style.Plain;

            var indent = new string(' ', item.Depth * 2);

            var text = (Converter ?? AccessibleTypeConverterHelper.ConvertToString)?.Invoke(item.Data) ?? item.Data.ToString() ?? "?";
            if (current)
            {
                text = text.RemoveMarkup().EscapeMarkup();
            }

            if (SearchText.Length > 0 && !(item.IsGroup && Mode == SelectionMode.Leaf))
            {
                text = AnsiMarkup.Highlight(text, SearchText, SearchHighlightStyle);
            }

            return new Markup(indent + prompt + " " + text, style);
        });
        return new Rows(rows);
    }
}
