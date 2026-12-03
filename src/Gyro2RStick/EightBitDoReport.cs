namespace Gyro2RStick;

internal readonly record struct ControllerState(
    bool Up,
    bool Down,
    bool Left,
    bool Right,
    bool A,
    bool B,
    bool X,
    bool Y,
    bool Start,
    bool Back,
    bool Guide,
    bool LeftThumb,
    bool RightThumb,
    bool LeftShoulder,
    bool RightShoulder,
    short LeftX,
    short LeftY,
    short RightX,
    short RightY,
    byte LeftTrigger,
    byte RightTrigger,
    short GyroPitch,
    short GyroYaw);

internal static class EightBitDoReport
{
    public const int VendorId = 0x2DC8;
    public const int ProductId = 0x6009;

    public static bool TryParse(ReadOnlySpan<byte> report, out ControllerState state)
    {
        state = default;
        if (report.Length < 27 || report[0] is not (0x01 or 0x03 or 0x04))
        {
            return false;
        }

        var hat = report[1];
        var buttons = report[8];
        var systemButtons = report[9];

        state = new ControllerState(
            Up: hat is 0 or 1 or 7,
            Down: hat is 3 or 4 or 5,
            Left: hat is 5 or 6 or 7,
            Right: hat is 1 or 2 or 3,
            A: (buttons & 0x01) != 0,
            B: (buttons & 0x02) != 0,
            X: (buttons & 0x08) != 0,
            Y: (buttons & 0x10) != 0,
            Start: (systemButtons & 0x08) != 0,
            Back: (systemButtons & 0x04) != 0,
            Guide: (systemButtons & 0x10) != 0,
            LeftThumb: (systemButtons & 0x20) != 0,
            RightThumb: (systemButtons & 0x40) != 0,
            LeftShoulder: (buttons & 0x40) != 0,
            RightShoulder: (buttons & 0x80) != 0,
            LeftX: ReadStickAxis(report[2]),
            LeftY: ReadStickAxis(report[3]),
            RightX: ReadStickAxis(report[4]),
            RightY: ReadStickAxis(report[5]),
            LeftTrigger: report[7],
            RightTrigger: report[6],
            GyroPitch: (short)-ReadInt16(report, 23),
            GyroYaw: ReadInt16(report, 25));
        return true;
    }

    private static short ReadStickAxis(byte value)
    {
        var delta = value - 127;
        return (short)Math.Clamp(delta * (delta < 0 ? 32768 / 127f : 32767 / 128f), short.MinValue, short.MaxValue);
    }

    private static short ReadInt16(ReadOnlySpan<byte> report, int offset)
    {
        return (short)(report[offset] | (report[offset + 1] << 8));
    }
}
