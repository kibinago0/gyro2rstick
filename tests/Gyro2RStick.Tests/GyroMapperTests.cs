using Xunit;

namespace Gyro2RStick.Tests;

public sealed class GyroMapperTests
{
    [Fact]
    public void CalibrationRemovesRestBiasAndMapsRotationLinearly()
    {
        var mapper = new GyroMapper(new GyroSettings
        {
            CalibrationSeconds = 0.1,
            MaxRateDegreesPerSecond = 100,
            DeadzoneDegreesPerSecond = 0,
            SmoothingMilliseconds = 0
        });

        var calibrating = mapper.Update(2, -1, 0.05);
        Assert.False(calibrating.IsCalibrated);

        mapper.Update(2, -1, 0.05);
        var calibrated = mapper.Update(52, 49, 0.01);
        Assert.True(calibrated.IsCalibrated);
        Assert.Equal(0.5f, calibrated.X, 3);
        Assert.Equal(0.5f, calibrated.Y, 3);
    }

    [Fact]
    public void DeadzoneSuppressesNoiseAndLargeRatesSaturate()
    {
        var mapper = new GyroMapper(new GyroSettings
        {
            CalibrationSeconds = 0,
            MaxRateDegreesPerSecond = 100,
            DeadzoneDegreesPerSecond = 2,
            SmoothingMilliseconds = 0
        });

        var noise = mapper.Update(1, -1, 0.01);
        var saturated = mapper.Update(202, -202, 0.01);

        Assert.Equal(0, noise.X);
        Assert.Equal(0, noise.Y);
        Assert.Equal(1, saturated.X);
        Assert.Equal(-1, saturated.Y);
    }

    [Fact]
    public void InvalidSensitivitySettingsAreRejected()
    {
        var settings = new GyroSettings
        {
            MaxRateDegreesPerSecond = 1,
            DeadzoneDegreesPerSecond = 1
        };

        Assert.Throws<InvalidDataException>(settings.Validate);
    }
}
