namespace KutiDock.Core.Buds;

public sealed record BudsPairedDevice(ulong Address, string Name, bool Connected)
{
	public string AddressText => BudsAddress.Format(Address);
}
