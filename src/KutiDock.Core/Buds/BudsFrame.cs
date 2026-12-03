namespace KutiDock.Core.Buds;

public sealed record BudsFrame(byte MsgId, byte[] Payload, bool IsFragment, bool Flag1000);
