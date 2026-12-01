using System;
using System.Collections.Generic;
using System.Text;
namespace Web.Api.Core.Configuration;

public sealed class SlidingWindowRateLimit
{
    public required int IPAddressLimit { get; init; }
    public required int UserIdentityLimit { get; init; }
    public int Window { get; set; } = 10;
    public int QueueLimit { get; set; } = 2;
    public int SegmentsPerWindow { get; set; } = 8;
}
