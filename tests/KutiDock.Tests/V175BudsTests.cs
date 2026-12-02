using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using KutiDock.Core;
using KutiDock.Core.Buds;
using Xunit;

namespace KutiDock.Tests;

/// <summary>
/// 1.7.5: Galaxy Buds CRC-16/XMODEM, RFCOMM çerçeve kodlama/çözme, durum ayrıştırıcı,
/// komut baytları, SPP bağlantı politikası, Bluetooth adresi, ayar taşıma ve uç nokta eşleme testleri.
/// </summary>
public class V175BudsTests
{
    static byte[] BuildRawFrame(ushort header, byte msgId, byte[] payload, byte? overrideEom = null, ushort? overrideCrc = null)
    {
        int size = 1 + payload.Length + 2;
        var buf = new byte[1 + 2 + size + 1];
        buf[0] = BudsMsg.SOM;
        buf[1] = (byte)(header & 0xFF);
        buf[2] = (byte)(header >> 8);
        buf[3] = msgId;
        payload.CopyTo(buf, 4);
        var body = new byte[1 + payload.Length];
        body[0] = msgId;
        payload.CopyTo(body, 1);
        ushort crc = overrideCrc ?? BudsCrc16.Compute(body);
        buf[4 + payload.Length] = (byte)(crc & 0xFF);
        buf[5 + payload.Length] = (byte)(crc >> 8);
        buf[6 + payload.Length] = overrideEom ?? BudsMsg.EOM;
        return buf;
    }

    [Fact]
    public void Crc16_XmodemCheckValueAndEmpty()
    {
        Assert.Equal((ushort)0x0000, BudsCrc16.Compute(ReadOnlySpan<byte>.Empty));
        Assert.Equal((ushort)0x31C3, BudsCrc16.Compute(Encoding.ASCII.GetBytes("123456789")));

        var encoded = BudsFrameCodec.Encode(BudsMsg.SET_NOISE_CONTROLS, [1]);
        var reader = new BudsFrameReader();
        var frames = reader.Push(encoded);
        var frame = Assert.Single(frames);
        Assert.Equal(BudsMsg.SET_NOISE_CONTROLS, frame.MsgId);
        Assert.Equal(new byte[] { 1 }, frame.Payload);
    }

    [Fact]
    public void Encode_SetNoiseControlAnc_MatchesWireLayoutAndLittleEndian()
    {
        byte[] actual = BudsFrameCodec.Encode(BudsMsg.SET_NOISE_CONTROLS, [1]);
        ushort expectedCrc = BudsCrc16.Compute(new byte[] { 0x78, 0x01 });

        Assert.Equal(8, actual.Length);
        Assert.Equal(0xFD, actual[0]);
        Assert.Equal(0x04, actual[1]); // size = 4 (1 msgId + 1 payload + 2 CRC) LE
        Assert.Equal(0x00, actual[2]); // no flags
        Assert.Equal(0x78, actual[3]);
        Assert.Equal(0x01, actual[4]);
        Assert.Equal((byte)(expectedCrc & 0xFF), actual[5]);
        Assert.Equal((byte)(expectedCrc >> 8), actual[6]);
        Assert.Equal(0xDD, actual[7]);
    }

    [Fact]
    public void Decode_RoundTrip_SplitByteByByte_AndMultipleInOneRead()
    {
        var f1 = BudsFrameCodec.Encode(BudsMsg.NOISE_CONTROLS_UPDATE, [2]);
        var f2 = BudsFrameCodec.Encode(BudsMsg.EXTENDED_STATUS_UPDATED, [1, 2, 85, 90, 1, 1, 0x11, 70]);

        // Bayt bayt parçalı okuma
        var r1 = new BudsFrameReader();
        var decodedSplit = new List<BudsFrame>();
        foreach (byte b in f2)
            decodedSplit.AddRange(r1.Push(new[] { b }));
        var single = Assert.Single(decodedSplit);
        Assert.Equal(BudsMsg.EXTENDED_STATUS_UPDATED, single.MsgId);
        Assert.Equal(new byte[] { 1, 2, 85, 90, 1, 1, 0x11, 70 }, single.Payload);
        Assert.False(single.IsFragment);
        Assert.False(single.Flag1000);

        // Tek okumada iki çerçeve
        var combined = f1.Concat(f2).ToArray();
        var r2 = new BudsFrameReader();
        var pair = r2.Push(combined);
        Assert.Equal(2, pair.Count);
        Assert.Equal(BudsMsg.NOISE_CONTROLS_UPDATE, pair[0].MsgId);
        Assert.Equal(BudsMsg.EXTENDED_STATUS_UPDATED, pair[1].MsgId);
    }

    [Fact]
    public void Decode_ResyncsOnGarbage_BadCrc_WrongEom_AndOversizeHeader()
    {
        var good = BudsFrameCodec.Encode(BudsMsg.NOISE_CONTROLS_UPDATE, [1]);

        // Başta rastgele gürültü + yanlış EOM'lu sahte çerçeve
        var wrongEom = BuildRawFrame(4, BudsMsg.NOISE_CONTROLS_UPDATE, [0], overrideEom: 0xEE);
        var stream1 = new byte[] { 0x01, 0x02, 0xAA, 0xBB }.Concat(wrongEom).Concat(good).ToArray();
        var r1 = new BudsFrameReader();
        var res1 = r1.Push(stream1);
        var ok1 = Assert.Single(res1);
        Assert.Equal(new byte[] { 1 }, ok1.Payload);

        // Bozuk CRC düşürülür, sonraki geçerli çerçeve okunur
        var badCrc = BuildRawFrame(4, BudsMsg.NOISE_CONTROLS_UPDATE, [2], overrideCrc: 0xDEAD);
        var r2 = new BudsFrameReader();
        var res2 = r2.Push(badCrc.Concat(good).ToArray());
        var ok2 = Assert.Single(res2);
        Assert.Equal(new byte[] { 1 }, ok2.Payload);

        // Üst sınırı aşan boyut başlığı (0x0400 = 1024 > 1023) reddedilir, sonra gelen geçerli çerçeve kurtarılır
        var oversize = new byte[] { BudsMsg.SOM, 0x00, 0x04, 0x77, 0x00 };
        var r3 = new BudsFrameReader();
        var res3 = r3.Push(oversize.Concat(good).ToArray());
        var ok3 = Assert.Single(res3);
        Assert.Equal(BudsMsg.NOISE_CONTROLS_UPDATE, ok3.MsgId);
    }

    [Fact]
    public void Decode_ExposesFlagsAndParserSkipsFragments()
    {
        // 0x1000 (request/response) ve 0x2000 (fragment) bayrakları çözücüde görünür
        ushort hdrFrag = (ushort)(4 | BudsMsg.FlagFragment | BudsMsg.FlagRequestResponse);
        var fragFrameBytes = BuildRawFrame(hdrFrag, BudsMsg.NOISE_CONTROLS_UPDATE, [2]);
        var reader = new BudsFrameReader();
        var decoded = Assert.Single(reader.Push(fragFrameBytes));
        Assert.True(decoded.IsFragment);
        Assert.True(decoded.Flag1000);

        // Ayrıştırıcı parça (fragment) çerçevesini güvenle atlar
        var initial = BudsStatus.Empty with { NoiseMode = BudsNoiseMode.Anc };
        var after = BudsStatusParser.Apply(initial, decoded);
        Assert.Equal(BudsNoiseMode.Anc, after.NoiseMode);
    }

    [Fact]
    public void Parser_ExtendedStatusAndStatusUpdatedAndNoiseControl()
    {
        var ext = new BudsFrame(BudsMsg.EXTENDED_STATUS_UPDATED, new byte[] { 0x0C, 0x01, 100, 100, 1, 1, 0x33, 88, 99, 77 }, false, false);
        var st = BudsStatusParser.Apply(BudsStatus.Empty, ext);
        Assert.Equal(100, st.BatteryLeft);
        Assert.Equal(100, st.BatteryRight);
        Assert.Equal(88, st.BatteryCase);
        Assert.Equal(BudsPlacement.InCase, st.PlacementLeft);
        Assert.Equal(BudsPlacement.InCase, st.PlacementRight);
        Assert.Null(st.NoiseMode); // sonraki model baytları okunmaz

        // Kutu > 100 ise null, sol bilinmeyen + 0 pil ise null, sağ kulakta + 42
        var extPartial = new BudsFrame(BudsMsg.EXTENDED_STATUS_UPDATED, new byte[] { 0x0C, 0x01, 0, 42, 0, 1, 0x01, 255 }, false, false);
        var st2 = BudsStatusParser.Apply(st, extPartial);
        Assert.Null(st2.BatteryLeft);
        Assert.Equal(42, st2.BatteryRight);
        Assert.Null(st2.BatteryCase);
        Assert.Equal(BudsPlacement.Unknown, st2.PlacementLeft);
        Assert.Equal(BudsPlacement.Wearing, st2.PlacementRight);

        // STATUS_UPDATED (0x60) yerleşimi
        var statusMsg = new BudsFrame(BudsMsg.STATUS_UPDATED, new byte[] { 0x0A, 76, 81, 1, 1, 0x14, 65 }, false, false);
        var st3 = BudsStatusParser.Apply(BudsStatus.Empty, statusMsg);
        Assert.Equal(76, st3.BatteryLeft);
        Assert.Equal(81, st3.BatteryRight);
        Assert.Equal(65, st3.BatteryCase);
        Assert.Equal(BudsPlacement.Wearing, st3.PlacementLeft);
        Assert.Equal(BudsPlacement.InClosedCase, st3.PlacementRight);

        // Kısa payload güvenle yalnızca mevcut alanları okur
        var shortMsg = new BudsFrame(BudsMsg.STATUS_UPDATED, new byte[] { 0x0A, 50 }, false, false);
        var stShort = BudsStatusParser.Apply(BudsStatus.Empty with { PlacementLeft = BudsPlacement.Wearing }, shortMsg);
        Assert.Equal(50, stShort.BatteryLeft);
        Assert.Null(stShort.BatteryRight);
        Assert.Null(stShort.BatteryCase);

        // NOISE_CONTROLS_UPDATE (0x77)
        var nc = new BudsFrame(BudsMsg.NOISE_CONTROLS_UPDATE, new byte[] { (byte)BudsNoiseMode.Ambient }, false, false);
        var st4 = BudsStatusParser.Apply(st3, nc);
        Assert.Equal(BudsNoiseMode.Ambient, st4.NoiseMode);
    }

    [Fact]
    public void Commands_ProduceExpectedMsgIdAndPayload()
    {
        var reader = new BudsFrameReader();
        var modes = new[]
        {
            (BudsNoiseMode.Off, (byte)0),
            (BudsNoiseMode.Anc, (byte)1),
            (BudsNoiseMode.Ambient, (byte)2),
            (BudsNoiseMode.Adaptive, (byte)3),
        };
        foreach (var (mode, raw) in modes)
        {
            var f = Assert.Single(reader.Push(BudsCommands.SetNoiseControl(mode)));
            Assert.Equal(BudsMsg.SET_NOISE_CONTROLS, f.MsgId);
            Assert.Equal(new[] { raw }, f.Payload);
        }

        var start = Assert.Single(reader.Push(BudsCommands.FindStart()));
        Assert.Equal(BudsMsg.FIND_MY_EARBUDS_START, start.MsgId);
        Assert.Empty(start.Payload);

        var stop = Assert.Single(reader.Push(BudsCommands.FindStop()));
        Assert.Equal(BudsMsg.FIND_MY_EARBUDS_STOP, stop.MsgId);
        Assert.Empty(stop.Payload);
    }

    [Fact]
    public void LinkPolicy_ClassifiesOfficialAppAndUnavailable()
    {
        foreach (int err in new[]
        {
            BudsLinkPolicy.WsaEconnRefused,
            BudsLinkPolicy.WsaEaddrInUse,
            BudsLinkPolicy.WsaEtimedOut,
            BudsLinkPolicy.WsaEacces,
            BudsLinkPolicy.ImmediateRemoteClose,
        })
        {
            Assert.Equal(BudsSppState.OfficialAppConnected, BudsLinkPolicy.Classify(err, officialAppRunning: true));
            Assert.Equal(BudsSppState.ControlUnavailable, BudsLinkPolicy.Classify(err, officialAppRunning: false));
        }

        Assert.Equal(TimeSpan.FromSeconds(30), BudsLinkPolicy.RetryDelay(BudsSppState.OfficialAppConnected, 0));
        Assert.True(BudsLinkPolicy.IsOfficialAppProcessName("GalaxyBudsClient"));
        Assert.True(BudsLinkPolicy.IsOfficialAppProcessName("Galaxy Buds"));
        Assert.True(BudsLinkPolicy.IsOfficialAppProcessName("Samsung.GalaxyBuds"));
        Assert.False(BudsLinkPolicy.IsOfficialAppProcessName("notepad"));
    }

    [Fact]
    public void Address_ParseAndFormatRoundTrip()
    {
        ulong addr = 0x123456ABCDEFUL;
        Assert.Equal("12:34:56:AB:CD:EF", BudsAddress.Format(addr));
        Assert.Equal(addr, BudsAddress.Parse("12:34:56:ab:cd:ef"));
        Assert.Equal(addr, BudsAddress.Parse("12-34-56-AB-CD-EF"));
        Assert.Equal(addr, BudsAddress.Parse("123456abcdef"));
        Assert.False(BudsAddress.TryParse("", out _));
        Assert.False(BudsAddress.TryParse("12:34:56", out _));
        Assert.False(BudsAddress.TryParse("ZZ:34:56:AB:CD:EF", out _));
        Assert.Throws<FormatException>(() => BudsAddress.Parse("invalid"));
    }

    [Fact]
    public void SettingsMigration_AddsBudsOnceAndDefaultsContainItAfterWarp()
    {
        var fresh = new Settings();
        int warpIdx = fresh.Widgets.IndexOf("warp");
        int budsIdx = fresh.Widgets.IndexOf("buds");
        Assert.True(warpIdx >= 0 && budsIdx == warpIdx + 1);
        Assert.Equal("", fresh.BudsAddress);
        Assert.Equal("", fresh.BudsName);
        Assert.False(fresh.BudsAdaptiveExperimental);

        var old = new Settings
        {
            Version = 8,
            Widgets = new() { "start", "apps", "warp", "clock" },
        };
        old.Migrate();
        Assert.Equal(9, old.Version);
        Assert.Equal(new[] { "start", "apps", "warp", "buds", "clock" }, old.Widgets);

        // Kullanıcı kaldırırsa sonraki açılışta geri eklenmez
        old.Widgets.Remove("buds");
        old.Migrate();
        Assert.DoesNotContain("buds", old.Widgets);

        // WARP yoksa saat'ten önce eklenir
        var noWarp = new Settings
        {
            Version = 8,
            Widgets = new() { "start", "apps", "clock" },
        };
        noWarp.Migrate();
        Assert.Equal(new[] { "start", "apps", "buds", "clock" }, noWarp.Widgets);
    }

    [Fact]
    public void Matching_GroupsByContainerAndFallsBackToName()
    {
        var cidBuds = Guid.Parse("11111111-2222-3333-4444-555555555555");
        var cidOther = Guid.Parse("99999999-8888-7777-6666-555555555555");
        var endpoints = new[]
        {
            new AudioEndpointInfo("ep-other", cidOther, "Hoparlör (Realtek)", true),
            new AudioEndpointInfo("ep-a2dp", cidBuds, "Kulaklık (Galaxy Buds3 Pro (4A1B))", false),
            new AudioEndpointInfo("ep-hfp", cidBuds, "Kulaklıklı Mikrofon (Galaxy Buds3 Pro (4A1B) Hands-Free)", true),
        };

        var groups = BudsMatching.GroupByContainer(endpoints);
        Assert.Equal(2, groups.Count);
        var budsGroup = groups.Single(g => g.ContainerId == cidBuds);
        Assert.True(budsGroup.Connected);
        Assert.Equal(2, budsGroup.Endpoints.Count);

        // ContainerId ile eşleşme her iki uç noktayı da döndürür
        var byCid = BudsMatching.FindTargetEndpoints(endpoints, cidBuds, "Yanlış Ad");
        Assert.Equal(2, byCid.Count);

        // ContainerId yoksa ada göre eşleşir ve aynı kapsayıcıdaki tüm uç noktaları döndürür
        var byName = BudsMatching.FindTargetEndpoints(endpoints, Guid.Empty, "Galaxy Buds3 Pro (4A1B)");
        Assert.Equal(2, byName.Count);
        Assert.Contains(byName, e => e.Id == "ep-a2dp");
        Assert.Contains(byName, e => e.Id == "ep-hfp");

        // PnP Instance ID adres kontrolü ve cihaz sıralaması
        Assert.True(BudsMatching.InstanceIdHasAddress(@"BTHENUM\Dev_123456ABCDEF\8&12345&0&BluetoothDevice_123456ABCDEF", 0x123456ABCDEFUL));
        Assert.False(BudsMatching.InstanceIdHasAddress(@"BTHENUM\Dev_000000000001\...", 0x123456ABCDEFUL));

        var sorted = BudsMatching.SortPairedDevices(new[]
        {
            new BudsPairedDevice(0x01, "Logitech Mouse", true),
            new BudsPairedDevice(0x02, "Galaxy Buds3 Pro", false),
            new BudsPairedDevice(0x03, "Anker Buds", true),
        });
        Assert.Equal(new ulong[] { 0x03, 0x02, 0x01 }, sorted.Select(d => d.Address));
    }

    [Fact]
    public void StatusFormat_BatteryTiersAndTileLabels()
    {
        Assert.Equal(BudsStatusFormat.BatteryTier.Green, BudsStatusFormat.GetBatteryTier(21));
        Assert.Equal(BudsStatusFormat.BatteryTier.Orange, BudsStatusFormat.GetBatteryTier(20));
        Assert.Equal(BudsStatusFormat.BatteryTier.Orange, BudsStatusFormat.GetBatteryTier(11));
        Assert.Equal(BudsStatusFormat.BatteryTier.Red, BudsStatusFormat.GetBatteryTier(10));
        Assert.Equal(BudsStatusFormat.BatteryTier.Unknown, BudsStatusFormat.GetBatteryTier(null));

        var s = new BudsStatus(80, 75, 90, BudsPlacement.Wearing, BudsPlacement.Wearing, BudsNoiseMode.Anc);
        Assert.Equal("L 80 · R 75", BudsStatusFormat.TileStateText(true, true, false, true, BudsSppState.Connected, s));
        Assert.Equal("Resmi uygulama bağlı", BudsStatusFormat.TileStateText(true, true, false, true, BudsSppState.OfficialAppConnected, s));
        Assert.Equal("Seçilmedi", BudsStatusFormat.TileStateText(false, false, false, false, BudsSppState.Disconnected, BudsStatus.Empty));
        Assert.Equal("Bulunamadı", BudsStatusFormat.TileStateText(true, false, false, false, BudsSppState.Disconnected, BudsStatus.Empty));
        Assert.Equal("Bağlı değil", BudsStatusFormat.TileStateText(true, true, false, false, BudsSppState.Disconnected, BudsStatus.Empty));
    }
}
