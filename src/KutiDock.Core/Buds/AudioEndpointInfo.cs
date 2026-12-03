using System;

namespace KutiDock.Core.Buds;

public sealed record AudioEndpointInfo(string Id, Guid ContainerId, string FriendlyName, bool Active);
