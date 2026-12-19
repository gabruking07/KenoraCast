using KenoraCast.Core;
using Xunit;

namespace KenoraCast.Tests;
public sealed class TelemetryTests
{
    [Fact] public void Resolution_is_human_readable() => Assert.Equal("1920 x 1080", new StreamTelemetry("Phone", 1920, 1080, 60, 42, 18).Resolution);
    [Fact] public void Empty_telemetry_has_no_resolution() => Assert.Equal("-", StreamTelemetry.Empty.Resolution);
}
