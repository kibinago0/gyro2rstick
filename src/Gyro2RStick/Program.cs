using System.Diagnostics;
using System.IO;
using System.Text.Json;
using HidSharp;
using Nefarius.ViGEm.Client;
using Nefarius.ViGEm.Client.Exceptions;
using Nefarius.ViGEm.Client.Targets;
using Nefarius.ViGEm.Client.Targets.Xbox360;

namespace Gyro2RStick;

internal static class Program
{
    private const double GyroScaleDegreesPerSecond = 2000.0 / short.MaxValue;

    private static int Main()
    {
        Console.Title = "Gyro2RStick";
        using var cancellation = new CancellationTokenSource();
        Console.CancelKeyPress += (_, eventArgs) =>
        {
            eventArgs.Cancel = true;
            cancellation.Cancel();
        };

        var settingsPath = Path.Combine(AppContext.BaseDirectory, "gyro2rstick.json");
        var settings = JsonSerializer.Deserialize<GyroSettings>(File.ReadAllText(settingsPath))
                       ?? throw new InvalidDataException("Could not read gyro2rstick.json.");
        settings.Validate();

        Console.WriteLine("Gyro2RStick - 8BitDo Pro 3 D入力 / Bluetooth");
        Console.WriteLine("コントローラーをDモードで接続し、ジャイロ補正中は静止させてください。");
        Console.WriteLine("終了するには Ctrl+C を押してください。");

        using var vigem = new ViGEmClient();
        while (!cancellation.IsCancellationRequested)
        {
            var device = DeviceList.Local.GetHidDevices(
                    EightBitDoReport.VendorId,
                    EightBitDoReport.ProductId)
                .FirstOrDefault();

            if (device is null)
            {
                Console.WriteLine("8BitDo Pro 3 (VID 2DC8, PID 6009) の接続を待っています...");
                Thread.Sleep(1000);
                continue;
            }

            if (!device.TryOpen(out var stream))
            {
                Console.WriteLine("コントローラーを開けません。他のソフトを終了してから再試行してください。");
                Thread.Sleep(1000);
                continue;
            }

            using (stream)
            {
                var controller = vigem.CreateXbox360Controller();
                controller.AutoSubmitReport = false;
                try
                {
                    controller.Connect();
                }
                catch (VigemBusNotFoundException ex)
                {
                    Console.Error.WriteLine($"ViGEmBusを利用できません。必要なドライバーを導入してください: {ex.Message}");
                    return 1;
                }

                Console.WriteLine("コントローラー接続完了。ジャイロを補正しています...");

                try
                {
                    TryEnableEnhancedReports(stream, device);
                    RunController(stream, device, controller, settings, cancellation.Token);
                }
                finally
                {
                    SendNeutralReport(controller);
                    controller.Disconnect();
                }
            }
        }

        return 0;
    }

    private static void TryEnableEnhancedReports(HidStream stream, HidDevice device)
    {
        var length = device.GetMaxFeatureReportLength();
        if (length < 1)
        {
            throw new IOException("The controller does not expose a HID feature report.");
        }

        var featureReport = new byte[length];
        featureReport[0] = 0x06;
        stream.GetFeature(featureReport);
    }

    private static void RunController(
        HidStream stream,
        HidDevice device,
        IXbox360Controller controller,
        GyroSettings settings,
        CancellationToken cancellationToken)
    {
        stream.ReadTimeout = 1000;
        var report = new byte[device.GetMaxInputReportLength()];
        var mapper = new GyroMapper(settings);
        var timer = Stopwatch.StartNew();
        var previousTimestamp = timer.Elapsed.TotalSeconds;
        var wasCalibrated = false;

        while (!cancellationToken.IsCancellationRequested)
        {
            int count;
            try
            {
                count = stream.Read(report, 0, report.Length);
            }
            catch (TimeoutException)
            {
                continue;
            }
            catch (IOException ex)
            {
                Console.WriteLine($"コントローラーが切断されました: {ex.Message}");
                return;
            }

            if (count <= 0 || !EightBitDoReport.TryParse(report.AsSpan(0, count), out var state))
            {
                continue;
            }

            var now = timer.Elapsed.TotalSeconds;
            var deltaSeconds = Math.Clamp(now - previousTimestamp, 0.001, 0.1);
            previousTimestamp = now;
            var gyro = mapper.Update(
                state.GyroYaw * GyroScaleDegreesPerSecond,
                state.GyroPitch * GyroScaleDegreesPerSecond,
                deltaSeconds);

            if (gyro.IsCalibrated && !wasCalibrated)
            {
                wasCalibrated = true;
                Console.WriteLine("ジャイロ補正完了。操作できます。");
            }

            SetButtons(controller, state);
            controller.SetAxisValue(Xbox360Axis.LeftThumbX, state.LeftX);
            controller.SetAxisValue(Xbox360Axis.LeftThumbY, state.LeftY);
            controller.SetAxisValue(Xbox360Axis.RightThumbX, CombineAxes(state.RightX, gyro.X));
            controller.SetAxisValue(Xbox360Axis.RightThumbY, CombineAxes(state.RightY, gyro.Y));
            controller.SetSliderValue(Xbox360Slider.LeftTrigger, state.LeftTrigger);
            controller.SetSliderValue(Xbox360Slider.RightTrigger, state.RightTrigger);
            controller.SubmitReport();
        }
    }

    private static short CombineAxes(short physicalAxis, float gyroAxis)
    {
        var combined = physicalAxis / 32767.0 + gyroAxis;
        return (short)Math.Clamp(combined * 32767, short.MinValue, short.MaxValue);
    }

    private static void SetButtons(IXbox360Controller controller, ControllerState state)
    {
        controller.SetButtonState(Xbox360Button.Up, state.Up);
        controller.SetButtonState(Xbox360Button.Down, state.Down);
        controller.SetButtonState(Xbox360Button.Left, state.Left);
        controller.SetButtonState(Xbox360Button.Right, state.Right);
        controller.SetButtonState(Xbox360Button.A, state.A);
        controller.SetButtonState(Xbox360Button.B, state.B);
        controller.SetButtonState(Xbox360Button.X, state.X);
        controller.SetButtonState(Xbox360Button.Y, state.Y);
        controller.SetButtonState(Xbox360Button.Start, state.Start);
        controller.SetButtonState(Xbox360Button.Back, state.Back);
        controller.SetButtonState(Xbox360Button.Guide, state.Guide);
        controller.SetButtonState(Xbox360Button.LeftThumb, state.LeftThumb);
        controller.SetButtonState(Xbox360Button.RightThumb, state.RightThumb);
        controller.SetButtonState(Xbox360Button.LeftShoulder, state.LeftShoulder);
        controller.SetButtonState(Xbox360Button.RightShoulder, state.RightShoulder);
    }

    private static void SendNeutralReport(IXbox360Controller controller)
    {
        SetButtons(controller, default);
        controller.SetAxisValue(Xbox360Axis.LeftThumbX, 0);
        controller.SetAxisValue(Xbox360Axis.LeftThumbY, 0);
        controller.SetAxisValue(Xbox360Axis.RightThumbX, 0);
        controller.SetAxisValue(Xbox360Axis.RightThumbY, 0);
        controller.SetSliderValue(Xbox360Slider.LeftTrigger, 0);
        controller.SetSliderValue(Xbox360Slider.RightTrigger, 0);
        controller.SubmitReport();
    }
}
