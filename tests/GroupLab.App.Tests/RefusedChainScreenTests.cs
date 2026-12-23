using Avalonia.Headless.XUnit;
using GroupLab.App;
using GroupLab.Core.Detection;
using GroupLab.Core.Imaging;
using GroupLab.Core.Marking;

namespace GroupLab.App.Tests;

/// <summary>Alan, 2026-12-23: when a long chain of shots moved to the next bull is refused, the figures say which two bulls to look at.</summary>
public class RefusedChainScreenTests
{
    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheTwoBullsToLookAtAreSaidAboveTheFigures(bool refused)
    {
        var store = new AppSettingsStore(Path.Combine(Path.GetTempPath(), $"grouplab-settings-{Guid.NewGuid():N}.json"));
        store.SaveUnits(UnitSettings.Imperial);
        var window = new MainWindow(store) { Width = 1400, Height = 900 };
        window.Show();
        var bulls = Enumerable.Range(0, 5).Select(i => new BullAim(i, (i + 1).ToString(System.Globalization.CultureInfo.InvariantCulture),
            new PointD(100 + (i * 100), 100), Scoring: true, Declared: new PointD(400 + (i * 500), 300))).ToList();
        window.Session.Open(@"C:\a-sheet.png");
        window.Session.LoadDetections(new LengthReference(new PointD(0, 0), new PointD(100, 0), 1), bulls, [],
            new ShotAssignmentResult(AssignmentMethod.OneToOne, "as many shots as bulls", []) { Refused = refused ? new RefusedChain(0, 4, 3) : null }, [], "test");
        window.Session.AddShot(new PointD(110, 105), 1);
        window.RefreshForTests();

        Assert.Equal(refused, window.StatisticsText.Any(t => t.StartsWith("Bull 1 has no hole and bull 5 has two.", StringComparison.Ordinal)));
        window.Close();
    }
}
