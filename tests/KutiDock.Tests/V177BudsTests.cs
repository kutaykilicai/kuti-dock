using KutiDock.Core.Buds;
using Xunit;

namespace KutiDock.Tests;

public class V177BudsTests
{
    [Fact]
    public void IsNoInterface_RecognizesENoInterface()
    {
        Assert.True(BudsAudioPolicy.IsNoInterface(unchecked((int)0x80004002)));
        Assert.False(BudsAudioPolicy.IsNoInterface(0));
        Assert.False(BudsAudioPolicy.IsNoInterface(unchecked((int)0x80004001)));
    }

    [Fact]
    public void ShouldTryFilterTopology_OnActivateFailures()
    {
        Assert.True(BudsAudioPolicy.ShouldTryFilterTopology(BudsAudioPolicy.ENoInterface));
        Assert.True(BudsAudioPolicy.ShouldTryFilterTopology(BudsAudioPolicy.ENotImpl));
        Assert.True(BudsAudioPolicy.ShouldTryFilterTopology(BudsAudioPolicy.EFail));
        Assert.False(BudsAudioPolicy.ShouldTryFilterTopology(0));
    }

    [Fact]
    public void ShouldRadioDisconnect_OnlyIfStillConnected()
    {
        Assert.True(BudsAudioPolicy.ShouldRadioDisconnect(anyKsSuccess: true, stillConnectedAfterWait: true));
        Assert.True(BudsAudioPolicy.ShouldRadioDisconnect(anyKsSuccess: false, stillConnectedAfterWait: true));
        Assert.False(BudsAudioPolicy.ShouldRadioDisconnect(anyKsSuccess: true, stillConnectedAfterWait: false));
        Assert.False(BudsAudioPolicy.ShouldRadioDisconnect(anyKsSuccess: false, stillConnectedAfterWait: false));
    }

    [Fact]
    public void AddressToRadioBuffer_LittleEndianEightBytes()
    {
        // 7C:7B:BF:50:FF:DB  →  0x7C7BBF50FFDB
        Assert.True(BudsAddress.TryParse("7C:7B:BF:50:FF:DB", out ulong addr));
        Assert.Equal(0x7C7BBF50FFDBUL, addr);
        var buf = BudsAudioPolicy.AddressToRadioBuffer(addr);
        Assert.Equal(8, buf.Length);
        Assert.Equal(new byte[] { 0xDB, 0xFF, 0x50, 0xBF, 0x7B, 0x7C, 0x00, 0x00 }, buf);
        Assert.Equal(addr, BudsAudioPolicy.AddressFromRadioBuffer(buf));
    }

    [Fact]
    public void FilterPathFromGlobalId_StripsPrefixAndPin()
    {
        const string sample =
            @"{2}.\\?\bthenum#{0000110b-0000-1000-8000-00805f9b34fb}_vid&00010075_pid&a013#8&344d36a&0&7c7bbf50ffdb_c00000000#{6994ad04-93ef-11d0-a3cc-00a0c9223196}\src/00010001";
        const string expected =
            @"\\?\bthenum#{0000110b-0000-1000-8000-00805f9b34fb}_vid&00010075_pid&a013#8&344d36a&0&7c7bbf50ffdb_c00000000#{6994ad04-93ef-11d0-a3cc-00a0c9223196}";
        Assert.Equal(expected, BudsAudioPolicy.FilterPathFromGlobalId(sample));

        const string wave =
            @"{2}.\\?\bthhfenum#bthhfpaudio#9&21f123c0&2&97#{6994ad04-93ef-11d0-a3cc-00a0c9223196}\wave/00010002";
        const string expectedWave =
            @"\\?\bthhfenum#bthhfpaudio#9&21f123c0&2&97#{6994ad04-93ef-11d0-a3cc-00a0c9223196}";
        Assert.Equal(expectedWave, BudsAudioPolicy.FilterPathFromGlobalId(wave));

        Assert.Null(BudsAudioPolicy.FilterPathFromGlobalId(null));
        Assert.Null(BudsAudioPolicy.FilterPathFromGlobalId("not-a-path"));
        Assert.Null(BudsAudioPolicy.FilterPathFromGlobalId(""));
    }
}
