using System;

namespace KutiDock.Mac.Interop;

internal struct PROPERTYKEY
{
	public Guid fmtid;

	public uint pid;

	public PROPERTYKEY(Guid fmtid, uint pid)
	{
		this.fmtid = fmtid;
		this.pid = pid;
	}
}
