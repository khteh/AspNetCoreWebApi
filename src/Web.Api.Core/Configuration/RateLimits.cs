using System;
using System.Collections.Generic;
using System.Text;
namespace Web.Api.Core.Configuration;

public sealed class RateLimits
{
    public required int IPAddressLimit { get; init; }
    public required int UserIdentityLimit { get; init; }
}
