namespace FinanceApp.Models;

/// <summary>
/// What a field's "?" button shows: what the field is for, its options (or examples) one by one, and a tip.
/// </summary>
public record FieldHelp(string Icon, string Title, string Summary)
{
    public IReadOnlyList<FieldHelpItem> Items { get; init; } = [];
    public string Tip { get; init; } = string.Empty;
    public bool HasTip => Tip.Length > 0;
}

/// <summary>
/// One option of the field explained, e.g. "Parcelada", or an example of how to fill it in.
/// </summary>
public record FieldHelpItem(string Icon, string Title, string Text);
