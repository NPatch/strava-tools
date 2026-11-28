namespace Spectre.Console;

/// <summary>
/// Contains extension methods for <see cref="SelectionMenu{T}"/>.
/// </summary>
public static class SelectionMenuExtensions
{
    /// <summary>
    /// Sets the selection mode.
    /// </summary>
    /// <typeparam name="T">The prompt result type.</typeparam>
    /// <param name="obj">The prompt.</param>
    /// <param name="mode">The selection mode.</param>
    /// <returns>The same instance so that multiple calls can be chained.</returns>
    public static SelectionMenu<T> Mode<T>(this SelectionMenu<T> obj, SelectionMode mode)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(obj);

        obj.Mode = mode;
        return obj;
    }

    /// <summary>
    /// Adds multiple choices.
    /// </summary>
    /// <typeparam name="T">The prompt result type.</typeparam>
    /// <param name="obj">The prompt.</param>
    /// <param name="choices">The choices to add.</param>
    /// <returns>The same instance so that multiple calls can be chained.</returns>
    public static SelectionMenu<T> AddChoice<T>(this SelectionMenu<T> obj, T choice)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(obj);
        obj.AddChoice(choice);
        return obj;
    }

    /// <summary>
    /// Adds multiple choices.
    /// </summary>
    /// <typeparam name="T">The prompt result type.</typeparam>
    /// <param name="obj">The prompt.</param>
    /// <param name="choices">The choices to add.</param>
    /// <returns>The same instance so that multiple calls can be chained.</returns>
    public static SelectionMenu<T> AddChoices<T>(this SelectionMenu<T> obj, params T[] choices)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(obj);

        foreach (var choice in choices)
        {
            obj.AddChoice(choice);
        }

        return obj;
    }

    /// <summary>
    /// Adds multiple choices.
    /// </summary>
    /// <typeparam name="T">The prompt result type.</typeparam>
    /// <param name="obj">The prompt.</param>
    /// <param name="choices">The choices to add.</param>
    /// <returns>The same instance so that multiple calls can be chained.</returns>
    public static SelectionMenu<T> AddChoices<T>(this SelectionMenu<T> obj, IEnumerable<T> choices)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(obj);

        foreach (var choice in choices)
        {
            obj.AddChoice(choice);
        }

        return obj;
    }

    /// <summary>
    /// Adds multiple grouped choices.
    /// </summary>
    /// <typeparam name="T">The prompt result type.</typeparam>
    /// <param name="obj">The prompt.</param>
    /// <param name="group">The group.</param>
    /// <param name="choices">The choices to add.</param>
    /// <returns>The same instance so that multiple calls can be chained.</returns>
    public static SelectionMenu<T> AddChoiceGroup<T>(this SelectionMenu<T> obj, T group, IEnumerable<T> choices)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(obj);

        var root = obj.AddChoice(group);
        foreach (var choice in choices)
        {
            root.AddChild(choice);
        }

        return obj;
    }

    /// <summary>
    /// Adds multiple grouped choices.
    /// </summary>
    /// <typeparam name="T">The prompt result type.</typeparam>
    /// <param name="obj">The prompt.</param>
    /// <param name="group">The group.</param>
    /// <param name="choices">The choices to add.</param>
    /// <returns>The same instance so that multiple calls can be chained.</returns>
    public static SelectionMenu<T> AddChoiceGroup<T>(this SelectionMenu<T> obj, T group, params T[] choices)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(obj);

        var root = obj.AddChoice(group);
        foreach (var choice in choices)
        {
            root.AddChild(choice);
        }

        return obj;
    }

    /// <summary>
    /// Sets the title.
    /// </summary>
    /// <typeparam name="T">The prompt result type.</typeparam>
    /// <param name="obj">The prompt.</param>
    /// <param name="title">The title markup text.</param>
    /// <returns>The same instance so that multiple calls can be chained.</returns>
    //public static SelectionMenu<T> Title<T>(this SelectionMenu<T> obj, string? title)
    //    where T : notnull
    //{
    //    ArgumentNullException.ThrowIfNull(obj);

    //    obj.Title = title;
    //    return obj;
    //}

    /// <summary>
    /// Sets how many choices that are displayed to the user.
    /// </summary>
    /// <typeparam name="T">The prompt result type.</typeparam>
    /// <param name="obj">The prompt.</param>
    /// <param name="pageSize">The number of choices that are displayed to the user.</param>
    /// <returns>The same instance so that multiple calls can be chained.</returns>
    //public static SelectionMenu<T> PageSize<T>(this SelectionMenu<T> obj, int pageSize)
    //    where T : notnull
    //{
    //    ArgumentNullException.ThrowIfNull(obj);

    //    if (pageSize <= 2)
    //    {
    //        throw new ArgumentException("Page size must be greater or equal to 3.", nameof(pageSize));
    //    }

    //    obj.PageSize = pageSize;
    //    return obj;
    //}

    /// <summary>
    /// Sets whether the selection should wrap around when reaching its edges.
    /// </summary>
    /// <typeparam name="T">The prompt result type.</typeparam>
    /// <param name="obj">The prompt.</param>
    /// <param name="shouldWrap">Whether the selection should wrap around.</param>
    /// <returns>The same instance so that multiple calls can be chained.</returns>
    public static SelectionMenu<T> WrapAround<T>(this SelectionMenu<T> obj, bool shouldWrap = true)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(obj);

        obj.WrapAround = shouldWrap;
        return obj;
    }

    /// <summary>
    /// Enables search for the prompt.
    /// </summary>
    /// <typeparam name="T">The prompt result type.</typeparam>
    /// <param name="obj">The prompt.</param>
    /// <returns>The same instance so that multiple calls can be chained.</returns>
    public static SelectionMenu<T> EnableSearch<T>(this SelectionMenu<T> obj)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(obj);

        obj.SearchEnabled = true;
        return obj;
    }

    /// <summary>
    /// Disables search for the prompt.
    /// </summary>
    /// <typeparam name="T">The prompt result type.</typeparam>
    /// <param name="obj">The prompt.</param>
    /// <returns>The same instance so that multiple calls can be chained.</returns>
    public static SelectionMenu<T> DisableSearch<T>(this SelectionMenu<T> obj)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(obj);

        obj.SearchEnabled = false;
        return obj;
    }

    /// <summary>
    /// Sets the text that will be displayed when no search text has been entered.
    /// </summary>
    /// <typeparam name="T">The prompt result type.</typeparam>
    /// <param name="obj">The prompt.</param>
    /// <param name="text">The text to display.</param>
    /// <returns>The same instance so that multiple calls can be chained.</returns>
    public static SelectionMenu<T> SearchPlaceholderText<T>(this SelectionMenu<T> obj, string? text)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(obj);

        obj.SearchPlaceholderText = text;
        return obj;
    }

    /// <summary>
    /// Sets the value that will be returned if the prompt is cancelled with 'ESC'.
    /// </summary>
    /// <typeparam name="T">The prompt result type.</typeparam>
    /// <param name="obj">The prompt.</param>
    /// <param name="cancelResultFunc">A Func that is returning a value on cancel.</param>
    /// <returns>The same instance so that multiple calls can be chained.</returns>
    public static SelectionMenu<T> AddCancelResult<T>(this SelectionMenu<T> obj, Func<T> cancelResultFunc, bool addAsChoice = false)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(obj);

        obj.CancelResult = cancelResultFunc;
        if (addAsChoice)
        {
            obj.AddChoice(obj.CancelResult.Invoke());
        }
        return obj;
    }

    /// <summary>
    /// Sets a Func that will be triggered if the prompt is cancelled with 'ESC'.
    /// </summary>
    /// <typeparam name="T">The prompt result type.</typeparam>
    /// <param name="obj">The prompt.</param>
    /// <param name="cancelResult">The value to be returned on cancel.</param>
    /// <returns>The same instance so that multiple calls can be chained.</returns>
    public static SelectionMenu<T> AddCancelResult<T>(this SelectionMenu<T> obj, T cancelResult, bool addAsChoice = false)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(obj);
        return obj.AddCancelResult(() => cancelResult, addAsChoice);
    }

    /// <summary>
    /// Sets the highlight style of the selected choice.
    /// </summary>
    /// <typeparam name="T">The prompt result type.</typeparam>
    /// <param name="obj">The prompt.</param>
    /// <param name="highlightStyle">The highlight style of the selected choice.</param>
    /// <returns>The same instance so that multiple calls can be chained.</returns>
    public static SelectionMenu<T> HighlightStyle<T>(this SelectionMenu<T> obj, Style highlightStyle)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(obj);

        obj.HighlightStyle = highlightStyle;
        return obj;
    }

    /// <summary>
    /// Sets the text that will be displayed if there are more choices to show.
    /// </summary>
    /// <typeparam name="T">The prompt result type.</typeparam>
    /// <param name="obj">The prompt.</param>
    /// <param name="text">The text to display.</param>
    /// <returns>The same instance so that multiple calls can be chained.</returns>
    //public static SelectionMenu<T> MoreChoicesText<T>(this SelectionMenu<T> obj, string? text)
    //    where T : notnull
    //{
    //    ArgumentNullException.ThrowIfNull(obj);

    //    obj.MoreChoicesText = text;
    //    return obj;
    //}

    /// <summary>
    /// Sets the function to create a display string for a given choice.
    /// </summary>
    /// <typeparam name="T">The prompt type.</typeparam>
    /// <param name="obj">The prompt.</param>
    /// <param name="displaySelector">The function to get a display string for a given choice.</param>
    /// <returns>The same instance so that multiple calls can be chained.</returns>
    public static SelectionMenu<T> UseConverter<T>(this SelectionMenu<T> obj, Func<T, string> displaySelector)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(obj);

        obj.Converter = displaySelector;
        return obj;
    }

    /// <summary>
    /// Sets the choice that will be selected when the prompt is first displayed.
    /// </summary>
    /// <typeparam name="T">The prompt result type.</typeparam>
    /// <param name="obj">The prompt.</param>
    /// <param name="defaultValue">The choice to show as selected when the prompt is first displayed.</param>
    /// <returns>The same instance so that multiple calls can be chained.</returns>
    //public static SelectionMenu<T> DefaultValue<T>(this SelectionMenu<T> obj, T? defaultValue)
    //    where T : notnull
    //{
    //    ArgumentNullException.ThrowIfNull(obj);

    //    obj.DefaultValue = defaultValue;
    //    return obj;
    //}

    /// <summary>
    /// Sets the text that instructs the user of how to select items.
    /// </summary>
    /// <typeparam name="T">The prompt result type.</typeparam>
    /// <param name="obj">The prompt.</param>
    /// <param name="text">The text to display.</param>
    /// <returns>The same instance so that multiple calls can be chained.</returns>
    public static SelectionMenu<T> InstructionsText<T>(this SelectionMenu<T> obj, string? text)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(obj);

        obj.InstructionsText = text;
        return obj;
    }
}