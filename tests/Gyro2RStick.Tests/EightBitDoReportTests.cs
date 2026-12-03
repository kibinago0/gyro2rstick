using Xunit;

namespace Gyro2RStick.Tests;

public sealed class EightBitDoReportTests
{
    [Fact]
    public void ParsesAxesButtonsAndGyroFromEnhancedReport()
    {
        var report = new byte[34];
        report[0] = 0x01;
        report[1] = 2;
        report[2] = 0;
        report[3] = 127;
        report[4] = 255;
        report[5] = 127;
        report[6] = 180;
        report[7] = 90;
        report[8] = 0xC3;
        report[9] = 0x1C;
        WriteInt16(report, 23, 1000);
        WriteInt16(report, 25, -1000);

        var parsed = EightBitDoReport.TryParse(report, out var state);

        Assert.True(parsed);
        Assert.True(state.Right);
        Assert.True(state.A);
        Assert.True(state.B);
        Assert.True(state.LeftShoulder);
        Assert.True(state.RightShoulder);
        Assert.True(state.Start);
        Assert.True(state.Back);
        Assert.True(state.Guide);
        Assert.Equal(short.MinValue, state.LeftX);
        Assert.Equal(short.MaxValue, state.RightX);
        Assert.Equal((byte)90, state.LeftTrigger);
        Assert.Equal((byte)180, state.RightTrigger);
        Assert.Equal((short)-1000, state.GyroPitch);
        Assert.Equal((short)-1000, state.GyroYaw);
    }

    [Theory]
    [InlineData(0x02)]
    [InlineData(0x00)]
    public void RejectsUnsupportedReportIds(byte reportId)
    {
        var report = new byte[34];
        report[0] = reportId;

        Assert.False(EightBitDoReport.TryParse(report, out _));
    }

    [Fact]
    public void RejectsTruncatedReports()
    {
        var report = new byte[26];
        report[0] = 0x01;

        Assert.False(EightBitDoReport.TryParse(report, out _));
    }

    private static void WriteInt16(byte[] report, int offset, short value)
    {
        report[offset] = (byte)value;
        report[offset + 1] = (byte)(value >> 8);
    }
}
