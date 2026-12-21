# Cirreum.ServiceProvider Changelog

All notable changes to **Cirreum.ServiceProvider** are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Breaking

- Targets `net11.0` only. `net10.0` applications stay on 1.x. See [MIGRATION-v2.md](MIGRATION-v2.md).
- A health check `CachedResultTimeout` or `Timeout` of a day or more is refused when the instance is registered. A
  plain number in the configuration is read as days, so `300` kept a result for 300 days.
- `ToKebabCase` is internal. It was an extension in the `System` namespace, so it showed on every string.
- No longer references `Microsoft.Extensions.Caching.Memory` and `Microsoft.Extensions.Logging.Configuration`, which it
  does not use.

### Changed

- References `Cirreum.Providers` 2.0.0-preview.1.

## [1.1.7] - 2026-12-20

### Fixed

- `HealthChecks` set to `true` without `HealthOptions` registers a health check with the default options.
  Nothing was registered for providers that have no default options of their own.
- A blank entry in `ConnectionStrings` no longer hides the `ConnectionString` of the instance. When both are
  blank, the error names the instance.
- Instances whose keys have the same kebab-case form, such as `mainDb` and `main-db`, each get a health check.
  The second one had none; its name now ends in `-2`.
- The documentation:
  - the configuration sample in the README had no `Name`, and the registration sample did not register anything;
  - a duration written as a plain number is read as days;
  - a health check without `Timeout` has no timeout.

## [1.1.6] - 2026-12-14

### Updated

- Updated NuGet packages (.NET 10.0.16 security servicing wave).

## [1.1.5] - 2026-11-29

### Updated

- Updated NuGet packages (.NET 10.0.15 servicing wave).

## [1.1.4] - 2026-10-25

### Updated

- Updated NuGet packages.

## [1.1.3] - 2026-08-23

### Updated

- Updated NuGet packages.

## [1.1.2] - 2026-08-23

### Updated

- Updated NuGet packages.

## [1.1.1] - 2026-08-16

### Updated

- Updated NuGet packages.

## [1.1.0] - 2026-07-29

### Added

- `Identifier` on `ServiceProviderInstanceSettings` — "an Id associated with the provider, if
  required," mirroring the long-standing property on `SecretsProviderInstanceSettings` so both
  provider families share one convention. Implementations document their interpretation (Azure
  providers resolve it as the Entra tenant).
- `Credential` on `ServiceProviderInstanceSettings` — optional identity-based credential
  configuration, surfaced as a nested `Credential` block (`Mode`: `Default` / `ManagedIdentity` /
  `Developer`, plus optional `IdentityId`) using the shared `CredentialSettings` taxonomy from
  `Cirreum.Providers` 1.3.0. Nullable by design: absence means default credential behavior;
  presence lets implementations detect contradictory configuration (e.g. a credential block
  alongside key-based auth).

### Updated

- Updated NuGet packages.

## [1.0.23] - 2026-07-20

### Fixed

- The registrar's duplicate-registration guards were process-global static state
  (instance keys, health-check names, and connection-string hashes): a second host
  composed in the same process (the integration-test norm) was rejected for
  re-using an instance key or connection string its own composition had never
  seen — and, worse, silently received **no health-check registrations** at all,
  because the health-check dedup believed the first host's registrations covered
  the process. All guard state now lives in the service collection, so hosts are
  fully isolated (ADR-0028 principle; same defect class fixed in
  `Cirreum.AuthenticationProvider` 1.3.0 and `Cirreum.IdentityProvider` 1.0.8).
  The internal `ValidateConnectionString` extension gains an `IServiceCollection`
  parameter to carry the composition scope.
- First test suite (`tests/Cirreum.ServiceProvider.Tests.slnx`): the registration
  guards, cross-composition isolation, and per-composition health-check
  registration.

## [1.0.22] - 2026-07-18

### Updated

- Updated NuGet packages.

## [1.0.21] - 2026-07-04

### Updated

- Updated NuGet packages.

## [1.0.20] - 2026-07-04

### Updated

- Updated NuGet packages.

## [1.0.19] - 2026-06-05

### Fixed

- Updated dependencies to their latest versions to pick up upstream fixes:
  - `Cirreum.Providers` `1.1.1` → `1.2.1`
  - `Microsoft.Extensions.Caching.Memory` `10.0.7` → `10.0.8`
  - `Microsoft.Extensions.Diagnostics.HealthChecks` `10.0.7` → `10.0.8`
  - `Microsoft.Extensions.Logging.Configuration` `10.0.7` → `10.0.8`

## [1.0.18]

Baseline entry. Prior history predates this changelog.
