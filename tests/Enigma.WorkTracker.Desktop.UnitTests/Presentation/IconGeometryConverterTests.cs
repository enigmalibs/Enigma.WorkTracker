using System.Globalization;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Media;
using Enigma.Icons.Phosphor;
using Enigma.WorkTracker.Desktop.Presentation;
using Enigma.WorkTracker.Desktop.UnitTests.Headless;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.Presentation;

[Collection<HeadlessCollection>]
public sealed class IconGeometryConverterTests
{
    private readonly HeadlessSession _session;

    public IconGeometryConverterTests(HeadlessSession session) => _session = session;

    [Fact]
    public Task AnIcon_IsOneGeometry_HoweverOftenItIsShown() => _session.RunAsync(
        _ =>
        {
            IconGeometryConverter converter = new();
            object? Convert(object? value) => converter.Convert(value, typeof(Geometry), null, CultureInfo.InvariantCulture);

            Geometry bug = Assert.IsAssignableFrom<Geometry>(Convert(PhosphorIcon.Bug));
            Assert.Same(bug, Convert(PhosphorIcon.Bug));
            Assert.NotSame(bug, Convert(PhosphorIcon.Phone));
            Assert.Same(AvaloniaProperty.UnsetValue, Convert(null));
            return Task.CompletedTask;
        },
        TestContext.Current.CancellationToken);
}
