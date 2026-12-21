# Cirreum.ServiceProvider v1 → v2 Migration

## Why v2

v2 is the package's move to .NET 11. It also refuses a common mistake in the health check settings, and drops what it
exposed without need.

## Breaking Changes — Find/Replace Table

| Removed or changed | Replace with |
|---|---|
| `net10.0` | `net11.0`. A `net10.0` application stays on 1.x. |
| `"CachedResultTimeout": 60` | `"CachedResultTimeout": "00:01:00"`. `0` and `null` still turn caching off. |
| `"Timeout": 5` | `"Timeout": "00:00:05"` |
| `text.ToKebabCase()` | A helper of your own. |
| `Microsoft.Extensions.Caching.Memory`, when it came through this package | A reference of your own. |
| `Microsoft.Extensions.Logging.Configuration`, when it came through this package | A reference of your own. |

## New Capabilities

None. Everything in 1.1.7 is included.

## Migration Walkthrough

1. **Target `net11.0`** and use the .NET 11 SDK.
2. **Start the application.** The error names an instance whose health check has a duration of a day or more. Only
   instances with `HealthChecks` on are checked.
3. **If you maintain a provider package** whose health check uses `IMemoryCache`, reference
   `Microsoft.Extensions.Caching.Memory` and make sure that `AddMemoryCache()` is called.

## What Didn't Change

- The other settings: the same sections, keys and defaults.
- `ServiceProviderRegistrar`, its checks for duplicate keys and connection strings, and the names of the health checks.

## Downstream Package Impact

The service provider packages and the runtime packages that compose them need a version that targets `net11.0`. The ones
that cache health results need their own reference to `Microsoft.Extensions.Caching.Memory`.

## See also

- [CHANGELOG.md](CHANGELOG.md)
