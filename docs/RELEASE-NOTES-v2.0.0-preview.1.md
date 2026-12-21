# Cirreum.ServiceProvider 2.0.0-preview.1 — service providers on .NET 11

The first preview of Cirreum.ServiceProvider 2.0.0, the package's move to .NET 11.

## What's in this preview

**Targets `net11.0`.** `net10.0` applications stay on 1.x, which continues to be serviced.

**A health check duration of a day or more is refused at startup.** A plain number in the configuration is read as days,
so `"CachedResultTimeout": 60` kept a result for 60 days. The error names the instance and shows the right form.

**Less that leaks out.** `ToKebabCase` no longer shows on every string, and the package no longer brings in memory caching
and logging configuration, which it does not use.

**On `Cirreum.Providers` 2.0.0-preview.1.** Everything in 1.1.7 is included.

## Compatibility

Breaking: see [MIGRATION-v2.md](MIGRATION-v2.md). This is a prerelease; the 2.0.0 surface may still change before GA.

## See also

- [MIGRATION-v2.md](MIGRATION-v2.md)
- [CHANGELOG.md](CHANGELOG.md) — `[Unreleased]` collects every 2.0.0 change across the previews.
