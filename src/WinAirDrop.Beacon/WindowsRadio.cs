// SPDX-License-Identifier: GPL-2.0-only

using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Devices.Bluetooth.Advertisement;
using Windows.Storage.Streams;
using WinAirDrop.Ble;

namespace WinAirDrop.Beacon;

static class WindowsRadio
{
    public static int Run(string command, string[] args, byte version)
    {
        if (command == "watch")
            return Watch();
        return Advertise(version, ReadSeconds(args));
    }

    static int Watch()
    {
        var apple = 0;
        var airdrop = 0;
        var watcher = new BluetoothLEAdvertisementWatcher
        {
            ScanningMode = BluetoothLEScanningMode.Active,
        };
        watcher.Received += (_, e) =>
        {
            foreach (var md in e.Advertisement.ManufacturerData)
            {
                if (md.CompanyId != AirDropBeacon.CompanyId)
                    continue;
                var data = Bytes(md.Data);
                Interlocked.Increment(ref apple);
                foreach (var record in AirDropBeacon.Parse(data))
                {
                    if (record.Type != AirDropBeacon.Type)
                        continue;
                    Interlocked.Increment(ref airdrop);
                    Console.WriteLine(AirDropLog.Received(DateTimeOffset.UtcNow, e.RawSignalStrengthInDBm, data, record));
                }
            }
        };

        var stop = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Console.CancelKeyPress += (_, e) =>
        {
            e.Cancel = true;
            stop.TrySetResult();
        };

        watcher.Start();
        Console.WriteLine($"{AirDropLog.Timestamp(DateTimeOffset.UtcNow)} watch start");
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(10));
        while (!stop.Task.IsCompleted)
        {
            var tick = timer.WaitForNextTickAsync().AsTask();
            Task.WaitAny(stop.Task, tick);
            if (stop.Task.IsCompleted)
                break;
            Console.WriteLine(AirDropLog.Stats(DateTimeOffset.UtcNow, Volatile.Read(ref apple), Volatile.Read(ref airdrop)));
        }

        watcher.Stop();
        Console.WriteLine($"{AirDropLog.Timestamp(DateTimeOffset.UtcNow)} watch stop");
        return 0;
    }

    static int Advertise(byte version, int? seconds)
    {
        var payload = Program.BuildPayload(version);
        var publisher = new BluetoothLEAdvertisementPublisher();
        publisher.Advertisement.ManufacturerData.Add(
            new BluetoothLEManufacturerData(AirDropBeacon.CompanyId, payload.AsBuffer()));

        var status = new TaskCompletionSource<BluetoothLEAdvertisementPublisherStatus>(TaskCreationOptions.RunContinuationsAsynchronously);
        publisher.StatusChanged += (_, e) =>
        {
            Console.WriteLine($"{AirDropLog.Timestamp(DateTimeOffset.UtcNow)} adv status={e.Status} error={e.Error}");
            if (e.Status is BluetoothLEAdvertisementPublisherStatus.Started or BluetoothLEAdvertisementPublisherStatus.Aborted)
                status.TrySetResult(e.Status);
        };

        Console.WriteLine(AirDropLog.Advertise(DateTimeOffset.UtcNow, payload));
        publisher.Start();
        if (!status.Task.Wait(TimeSpan.FromSeconds(5)) || status.Task.Result != BluetoothLEAdvertisementPublisherStatus.Started)
        {
            TryStop(publisher);
            Console.Error.WriteLine("Bluetooth did not start advertising.");
            return 1;
        }

        var stop = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Console.CancelKeyPress += (_, e) =>
        {
            e.Cancel = true;
            stop.TrySetResult();
        };
        if (seconds is int limit)
            Task.Delay(TimeSpan.FromSeconds(limit)).ContinueWith(_ => stop.TrySetResult());

        stop.Task.Wait();
        TryStop(publisher);
        Console.WriteLine($"{AirDropLog.Timestamp(DateTimeOffset.UtcNow)} adv stop");
        return 0;
    }

    static int? ReadSeconds(string[] args)
    {
        for (var i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "--seconds" && int.TryParse(args[i + 1], out var seconds) && seconds > 0)
                return seconds;
        }

        return null;
    }

    static byte[] Bytes(IBuffer buffer)
    {
        var data = new byte[buffer.Length];
        using var reader = DataReader.FromBuffer(buffer);
        reader.ReadBytes(data);
        return data;
    }

    static void TryStop(BluetoothLEAdvertisementPublisher publisher)
    {
        try
        {
            publisher.Stop();
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"adv stop failed: {ex.Message}");
        }
    }
}
