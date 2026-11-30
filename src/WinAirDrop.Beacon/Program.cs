// SPDX-License-Identifier: GPL-2.0-only

using System.Security.Cryptography;
using WinAirDrop.Ble;

namespace WinAirDrop.Beacon;

/// <summary>
/// Watches and sends the AirDrop BLE wake record. No Wi-Fi driver, no TCP.
/// </summary>
public static class Program
{
    public static int Main(string[] args)
    {
        if (args.Length == 0 || args[0] is "-h" or "--help" or "help")
        {
            Console.WriteLine("""
                winairdrop-beacon — AirDrop BLE wake record (company 004C, type 05)

                  watch                  log received type-05 records until Ctrl+C
                  advertise [--seconds N] [--version 03|01]
                                         advertise one record until Ctrl+C or N seconds
                  show [--version 03|01]
                                         print the record this PC would send, and exit

                version 03 matches the iOS 26.6 measurement (default).
                version 01 is the winawdl / nekodrop prefix of eight zero bytes.
                iOS 27.2.1 has no published beacon capture; watch logs the version byte.
                """);
            return args.Length == 0 ? 1 : 0;
        }

        var command = args[0];
        var version = ReadVersion(args);
        if (version < 0)
            return 2;

        if (command == "show")
        {
            Console.WriteLine(BuildLine(DateTimeOffset.UtcNow, (byte)version));
            return 0;
        }

        if (command is not ("watch" or "advertise"))
        {
            Console.Error.WriteLine($"Unknown command '{command}'. Try --help.");
            return 2;
        }

#if WINDOWS
        return WindowsRadio.Run(command, args, (byte)version);
#else
        Console.Error.WriteLine("watch and advertise run on Windows, where the Bluetooth radio is. Use 'show' or 'dotnet test' here.");
        return 2;
#endif
    }

    public static int ReadVersion(string[] args)
    {
        for (var i = 0; i < args.Length - 1; i++)
        {
            if (args[i] != "--version")
                continue;
            if (args[i + 1] is "03" or "3")
                return AirDropBeacon.MeasuredVersion;
            if (args[i + 1] is "01" or "1")
                return AirDropBeacon.LegacyVersion;
            Console.Error.WriteLine("--version must be 03 or 01.");
            return -1;
        }

        return AirDropBeacon.MeasuredVersion;
    }

    public static byte[] BuildPayload(byte version)
    {
        Span<byte> prefix = stackalloc byte[8];
        Span<byte> hashes = stackalloc byte[8];
        RandomNumberGenerator.Fill(hashes);
        var value = AirDropBeacon.BuildValue(version, prefix, hashes);
        return AirDropBeacon.BuildPayload(value);
    }

    public static string BuildLine(DateTimeOffset time, byte version) =>
        AirDropLog.Advertise(time, BuildPayload(version));
}
