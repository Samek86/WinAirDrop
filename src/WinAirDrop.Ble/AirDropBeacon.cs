// SPDX-License-Identifier: GPL-2.0-only

using System.Globalization;

namespace WinAirDrop.Ble;

/// <summary>
/// One Apple continuity record inside manufacturer data:
/// type (1) | declared length (1) | value (declared length bytes).
/// </summary>
public readonly record struct ContinuityRecord(byte Type, byte DeclaredLength, byte[] Value, bool Truncated);

/// <summary>
/// AirDrop wake record. Company ID <c>0x004C</c>, type <c>0x05</c>, value length <c>0x12</c>.
/// The 18-byte value is prefix(8) | version(1) | hashes(8) | tail(1). It carries no channel.
/// iOS 26.6 measured version <c>0x03</c> and a 4-byte prefix in the first half of the 8-byte field.
/// winawdl sends version <c>0x01</c> and an all-zero prefix. iOS 27.2.1 is not yet measured.
/// </summary>
public static class AirDropBeacon
{
    public const ushort CompanyId = 0x004C;
    public const byte Type = 0x05;
    public const byte ValueLength = 0x12;
    public const byte MeasuredVersion = 0x03;
    public const byte LegacyVersion = 0x01;

    public static IReadOnlyList<ContinuityRecord> Parse(ReadOnlySpan<byte> manufacturerData)
    {
        var records = new List<ContinuityRecord>();
        var offset = 0;
        while (offset + 2 <= manufacturerData.Length)
        {
            var type = manufacturerData[offset];
            var length = manufacturerData[offset + 1];
            var valueAt = offset + 2;
            if (valueAt + length > manufacturerData.Length)
            {
                var available = manufacturerData.Length - valueAt;
                var partial = available > 0 ? manufacturerData.Slice(valueAt, available).ToArray() : Array.Empty<byte>();
                records.Add(new ContinuityRecord(type, length, partial, Truncated: true));
                break;
            }

            records.Add(new ContinuityRecord(type, length, manufacturerData.Slice(valueAt, length).ToArray(), Truncated: false));
            offset = valueAt + length;
        }

        return records;
    }

    public static byte[] BuildValue(byte version, ReadOnlySpan<byte> prefix8, ReadOnlySpan<byte> hashes8)
    {
        if (prefix8.Length != 8)
            throw new ArgumentException("AirDrop prefix is 8 bytes.", nameof(prefix8));
        if (hashes8.Length != 8)
            throw new ArgumentException("AirDrop hash field is 8 bytes.", nameof(hashes8));

        var value = new byte[ValueLength];
        prefix8.CopyTo(value);
        value[8] = version;
        hashes8.CopyTo(value.AsSpan(9));
        value[17] = 0x00;
        return value;
    }

    public static byte[] BuildPayload(ReadOnlySpan<byte> value)
    {
        if (value.Length != ValueLength)
            throw new ArgumentException("AirDrop value is 18 bytes.", nameof(value));

        var payload = new byte[2 + ValueLength];
        payload[0] = Type;
        payload[1] = ValueLength;
        value.CopyTo(payload.AsSpan(2));
        return payload;
    }

    public static bool HasStandardValue(ContinuityRecord record) =>
        record.Type == Type && !record.Truncated && record.DeclaredLength == ValueLength && record.Value.Length == ValueLength;
}

public static class AirDropLog
{
    public static string Timestamp(DateTimeOffset time) =>
        time.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);

    public static string Received(DateTimeOffset time, short rssi, ReadOnlySpan<byte> manufacturerData, ContinuityRecord record)
    {
        var standard = AirDropBeacon.HasStandardValue(record);
        var version = standard ? Hex(record.Value.AsSpan(8, 1)) : "--";
        var prefix = standard ? Hex(record.Value.AsSpan(0, 8)) : "--";
        var hashes = standard ? Hex(record.Value.AsSpan(9, 8)) : "--";
        var tail = standard ? Hex(record.Value.AsSpan(17, 1)) : "--";
        return string.Create(
            CultureInfo.InvariantCulture,
            $"{Timestamp(time)} rx company=004C type={record.Type:x2} declared_length={record.DeclaredLength} rssi={rssi} truncated={(record.Truncated ? 1 : 0)} version={version} prefix={prefix} hashes={hashes} tail={tail} raw={Hex(manufacturerData)}");
    }

    public static string Advertise(DateTimeOffset time, ReadOnlySpan<byte> payload)
    {
        var records = AirDropBeacon.Parse(payload);
        var record = records.Count == 1 ? records[0] : throw new ArgumentException("Advertisement payload must be one AirDrop record.", nameof(payload));
        if (!AirDropBeacon.HasStandardValue(record))
            throw new ArgumentException("Advertisement payload is not a standard AirDrop record.", nameof(payload));

        return string.Create(
            CultureInfo.InvariantCulture,
            $"{Timestamp(time)} adv start company=004C type=05 declared_length=18 version={Hex(record.Value.AsSpan(8, 1))} prefix={Hex(record.Value.AsSpan(0, 8))} hashes={Hex(record.Value.AsSpan(9, 8))} tail={Hex(record.Value.AsSpan(17, 1))} raw={Hex(payload)}");
    }

    public static string Stats(DateTimeOffset time, int appleRecords, int airdropRecords) =>
        string.Create(CultureInfo.InvariantCulture, $"{Timestamp(time)} stats apple_records={appleRecords} airdrop_records={airdropRecords}");

    public static string Hex(ReadOnlySpan<byte> bytes) => Convert.ToHexString(bytes).ToLowerInvariant();
}
