using System;
using System.Collections.Generic;

namespace KutiDock.Core.Buds;

public sealed record AudioDeviceGroup(Guid ContainerId, IReadOnlyList<AudioEndpointInfo> Endpoints, bool Connected);
