// SPDX-License-Identifier: GPL-2.0-only

using Xunit;
using WinAirDrop.Ble;

namespace WinAirDrop.Ble.Tests;

public class AirDropBeaconTests
{
    static readonly byte[] Prefix = [0xaa, 0xbb, 0xcc, 0xdd, 0x00, 0x00, 0x00, 0x00];
    static readonly byte[] Hashes = [0x11, 0x22, 0x33, 0x44, 0x55, 0x66, 0x77, 0x88];
    static readonly DateTimeOffset When = new(2026, 12, 1, 15, 4, 12, 18, TimeSpan.Zero);

    [Fact]
    public void Build_round_trips_ios26_shape()
    {
        var value = AirDropBeacon.BuildValue(AirDropBeacon.MeasuredVersion, Prefix, Hashes);
        var payload = AirDropBeacon.BuildPayload(value);

        Assert.Equal(18, value.Length);
        Assert.Equal(20, payload.Length);
        Assert.Equal(AirDropBeacon.Type, payload[0]);
        Assert.Equal(AirDropBeacon.ValueLength, payload[1]);
        Assert.Equal((byte)0x03, value[8]);
        Assert.Equal((byte)0x00, value[17]);

        var records = AirDropBeacon.Parse(payload);
        var record = Assert.Single(records);
        Assert.True(AirDropBeacon.HasStandardValue(record));
        Assert.Equal(Prefix, record.Value[..8]);
        Assert.Equal(Hashes, record.Value[9..17]);
    }

    [Fact]
    public void Build_round_trips_legacy_version_01()
    {
        var payload = AirDropBeacon.BuildPayload(AirDropBeacon.BuildValue(AirDropBeacon.LegacyVersion, new byte[8], Hashes));
        var record = Assert.Single(AirDropBeacon.Parse(payload));

        Assert.Equal(AirDropBeacon.LegacyVersion, record.Value[8]);
        Assert.Equal(new byte[8], record.Value[..8]);
        Assert.Equal((byte)0x00, record.Value[17]);
    }

    [Fact]
    public void Parse_finds_airdrop_after_another_record()
    {
        var airdrop = AirDropBeacon.BuildPayload(AirDropBeacon.BuildValue(0x03, Prefix, Hashes));
        var data = new byte[2 + 5 + airdrop.Length];
        data[0] = 0x10;
        data[1] = 0x05;
        airdrop.CopyTo(data, 7);

        var records = AirDropBeacon.Parse(data);
        Assert.Equal(2, records.Count);
        Assert.Equal((byte)0x10, records[0].Type);
        Assert.False(records[0].Truncated);
        Assert.True(AirDropBeacon.HasStandardValue(records[1]));
    }

    [Fact]
    public void Parse_marks_truncated_record_and_does_not_throw()
    {
        byte[] data = [0x05, 0x12, 0x01, 0x02, 0x03, 0x04];
        var record = Assert.Single(AirDropBeacon.Parse(data));

        Assert.Equal(AirDropBeacon.Type, record.Type);
        Assert.Equal((byte)0x12, record.DeclaredLength);
        Assert.True(record.Truncated);
        Assert.Equal(4, record.Value.Length);
        Assert.False(AirDropBeacon.HasStandardValue(record));
    }

    [Fact]
    public void Parse_empty_and_trailing_byte_yield_no_record()
    {
        Assert.Empty(AirDropBeacon.Parse(ReadOnlySpan<byte>.Empty));
        Assert.Empty(AirDropBeacon.Parse([0x05]));
    }

    [Fact]
    public void Received_line_carries_timestamp_length_and_rssi()
    {
        var payload = AirDropBeacon.BuildPayload(AirDropBeacon.BuildValue(0x03, Prefix, Hashes));
        var record = Assert.Single(AirDropBeacon.Parse(payload));
        var line = AirDropLog.Received(When, rssi: -62, payload, record);

        Assert.StartsWith("2026-12-01T15:04:12.018Z rx company=004C type=05 declared_length=18 rssi=-62 truncated=0 version=03 prefix=aabbccdd00000000 hashes=1122334455667788 tail=00 raw=0512", line);
        Assert.Contains("raw=0512aabbccdd0000000003112233445566778800", line);
    }

    [Fact]
    public void Advertise_line_matches_the_payload_nrf_connect_shows()
    {
        var payload = AirDropBeacon.BuildPayload(AirDropBeacon.BuildValue(0x03, new byte[8], Hashes));
        var line = AirDropLog.Advertise(When, payload);

        Assert.Contains("adv start company=004C type=05 declared_length=18 version=03 prefix=0000000000000000", line);
        Assert.StartsWith("0512", AirDropLog.Hex(payload));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    [InlineData(9)]
    public void BuildValue_rejects_wrong_field_lengths(int length)
    {
        var bytes = new byte[length];
        Assert.Throws<ArgumentException>(() => AirDropBeacon.BuildValue(0x03, bytes, Hashes));
        Assert.Throws<ArgumentException>(() => AirDropBeacon.BuildValue(0x03, Prefix, bytes));
    }
}
