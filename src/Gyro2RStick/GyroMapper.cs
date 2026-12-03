namespace Gyro2RStick;

internal sealed record GyroSettings
{
    public double CalibrationSeconds { get; init; } = 0.8;
    public double MaxRateDegreesPerSecond { get; init; } = 120.0;
    public double DeadzoneDegreesPerSecond { get; init; } = 1.2;
    public double SmoothingMilliseconds { get; init; } = 2.0;
    public bool InvertYaw { get; init; }
    public bool InvertPitch { get; init; }

    public void Validate()
    {
        if (!double.IsFinite(CalibrationSeconds) || CalibrationSeconds < 0 ||
            !double.IsFinite(MaxRateDegreesPerSecond) || MaxRateDegreesPerSecond <= 0 ||
            !double.IsFinite(DeadzoneDegreesPerSecond) || DeadzoneDegreesPerSecond < 0 ||
            DeadzoneDegreesPerSecond >= MaxRateDegreesPerSecond ||
            !double.IsFinite(SmoothingMilliseconds) || SmoothingMilliseconds < 0)
        {
            throw new InvalidDataException("gyro2rstick.json contains an invalid gyro setting.");
        }
    }
}

internal readonly record struct StickOutput(float X, float Y, bool IsCalibrated);

internal sealed class GyroMapper(GyroSettings settings)
{
    private double elapsed;
    private double biasYaw;
    private double biasPitch;
    private double samples;
    private double filteredYaw;
    private double filteredPitch;
    private bool calibrated;

    public StickOutput Update(double yawDegreesPerSecond, double pitchDegreesPerSecond, double deltaSeconds)
    {
        if (!calibrated)
        {
            elapsed += deltaSeconds;
            biasYaw += yawDegreesPerSecond;
            biasPitch += pitchDegreesPerSecond;
            samples++;

            if (elapsed < settings.CalibrationSeconds)
            {
                return new StickOutput(0, 0, false);
            }

            biasYaw /= samples;
            biasPitch /= samples;
            calibrated = true;
        }

        var yaw = (yawDegreesPerSecond - biasYaw) * (settings.InvertYaw ? -1 : 1);
        var pitch = (pitchDegreesPerSecond - biasPitch) * (settings.InvertPitch ? -1 : 1);
        var smoothingSeconds = settings.SmoothingMilliseconds / 1000.0;
        var alpha = smoothingSeconds == 0 ? 1 : deltaSeconds / (smoothingSeconds + deltaSeconds);
        filteredYaw += alpha * (yaw - filteredYaw);
        filteredPitch += alpha * (pitch - filteredPitch);

        return new StickOutput(MapRate(filteredYaw), MapRate(filteredPitch), true);
    }

    private float MapRate(double rate)
    {
        var magnitude = Math.Abs(rate);
        if (magnitude <= settings.DeadzoneDegreesPerSecond)
        {
            return 0;
        }

        var scaled = (magnitude - settings.DeadzoneDegreesPerSecond) /
                     (settings.MaxRateDegreesPerSecond - settings.DeadzoneDegreesPerSecond);
        return (float)(Math.CopySign(Math.Min(scaled, 1), rate));
    }
}
