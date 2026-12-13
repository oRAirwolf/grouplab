using System.Globalization;
using Avalonia.Controls;
using GroupLab.Core.Marking;

namespace GroupLab.Mobile;

/// <summary>
/// Suggestion 83 (Alan's yes, 2026-12-12): the shot distances used most recently, as one-tap choices under a distance box, in the person's
/// units; a tap fills the box. Kept by the settings wherever a distance is set, the computer's included, and never filled in by itself.
/// </summary>
internal sealed class RecentDistances : WrapPanel
{
    private readonly TextBox box;

    private readonly string id;

    public RecentDistances(TextBox box, string id)
    {
        this.box = box;
        this.id = id;
        Orientation = Avalonia.Layout.Orientation.Horizontal;
        ItemSpacing = 8;
        LineSpacing = 8;
        Offer();
    }

    /// <summary>The recent distances offered again, as kept now and in the units chosen now.</summary>
    public void Offer()
    {
        Children.Clear();
        var unit = Phone.Settings.LoadUnits().Distance;
        foreach (double inches in Phone.Settings.LoadRecentDistances())
        {
            string number = UnitSettings.DistanceFromInches(inches, unit).ToString("0.#", CultureInfo.CurrentCulture);
            Children.Add(Screens.Choice($"{number} {UnitSettings.Symbol(unit)}", () => box.Text = number).Id(id));
        }

        IsVisible = Children.Count > 0;
    }

    /// <summary>The distances offered, as their buttons read, for the tests.</summary>
    internal IReadOnlyList<string> Offered => [.. Children.OfType<Button>().Select(b => (b.Content as TextBlock)?.Text ?? b.Content as string ?? "")];
}
