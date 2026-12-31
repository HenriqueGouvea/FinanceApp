using CommunityToolkit.Mvvm.ComponentModel;

namespace FinanceApp.ViewModels;

/// <summary>
/// One category in the category report: its total in the month and its share of all the categories' totals.
/// </summary>
/// <param name="name">The category's name, or "Sem categoria".</param>
/// <param name="icon">The category's emoji.</param>
/// <param name="color">The category's color (hex), used by its slice or column.</param>
/// <param name="amount">What the month's entries of the category add up to.</param>
/// <param name="share">The share (0–1) of the sum of every category's total, so the chart's parts add up to a whole.</param>
/// <param name="entryCount">How many of the month's entries are in the category.</param>
public partial class CategoryReportRow(string name, string icon, string color, decimal amount, double share, int entryCount) : ObservableObject
{
    private static readonly System.Globalization.CultureInfo Culture = System.Globalization.CultureInfo.GetCultureInfo("pt-BR");

    public string Name { get; } = name;
    public string Icon { get; } = icon;
    public string Color { get; } = color;
    public decimal Amount { get; } = amount;
    public double Share { get; } = share;
    public int EntryCount { get; } = entryCount;

    /// <summary>
    /// The category's id, or null for "Sem categoria": keeps the row selected when the month reloads.
    /// </summary>
    public int? CategoryId { get; init; }

    /// <summary>
    /// The month's entries of the category, listed while the row (or its slice or column) is selected.
    /// </summary>
    public IReadOnlyList<CategoryReportEntry> Entries { get; init; } = [];

    /// <summary>
    /// Picked by the user: its entries are listed and added up with those of the other picked categories.
    /// </summary>
    [ObservableProperty] bool isSelected;

    public string ShareLabel => Share.ToString("P0", Culture);
    public string EntryCountLabel => CountLabel(EntryCount);

    public static string CountLabel(int count) => count == 1 ? "1 lançamento" : $"{count} lançamentos";
}
