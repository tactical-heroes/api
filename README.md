# Tactical Heroes API

Backend API service for Tactical Heroes.

## Stack

- .NET 10
- ASP.NET Core
- PostgreSQL
- EF Core migrator
- Docker
- Helm
- GitHub Actions

## Local Development

Restore packages:

```bash
dotnet restore PANiXiDA.TacticalHeroes.slnx
```

Build the solution:

```bash
dotnet build PANiXiDA.TacticalHeroes.slnx --configuration Release
```

Run tests:

```bash
dotnet test --solution PANiXiDA.TacticalHeroes.slnx --configuration Release
```

Identity and Compendium integration and functional tests run sequentially within
each assembly (`ParallelMode.None`). CI still runs separate test projects in
parallel. Database resets clear only the module schema and preserve migration
history and Wolverine's messaging tables, which remain in use by background workers.

Run the API:

```bash
dotnet run --project src/PANiXiDA.TacticalHeroes.Host/PANiXiDA.TacticalHeroes.Host.csproj
```

In the `Development` environment, open `/scalar` to explore the Identity and
Compendium APIs. For protected endpoints, enter an access token in the Bearer
authentication field without the `Bearer` prefix; Scalar adds the authorization
header automatically.

The host's `ScalarConfiguration:BearerAuthenticationSchemes` setting maps
`OpenIddict.Validation.AspNetCore` (protected API endpoints) and
`OpenIddict.Server.AspNetCore` (UserInfo) to Bearer authentication in OpenAPI.
This setting describes authentication in the documentation; endpoint access rules
remain unchanged.

Run the EF migrator:

```bash
dotnet run --project tools/PANiXiDA.TacticalHeroes.Ef.Migrator/PANiXiDA.TacticalHeroes.Ef.Migrator.csproj --configuration Release
```

## Observability

The host uses the `PANiXiDA.Core.Observability` MSBuild SDK. Its `.csproj`
references `<Sdk Name="PANiXiDA.Core.Observability" />`; the SDK version is pinned in
`global.json` under `msbuild-sdks`, separately from central NuGet package versions.
The existing `builder.AddObservability()` call is unchanged. Server dependencies
include ASP.NET Core, HTTP, Runtime, and Npgsql instrumentation and OTLP export;
the SDK does not add Blazor WebAssembly dependencies to this backend.

The SDK is resolved from NuGet during project evaluation, before restore,
formatting, or tests. Application telemetry configuration is unchanged.

## Claim Catalogs

Common provides `Permissions.All`, grouped by module and resource. Module names
are display metadata and do not grant access.
Named permissions follow the same hierarchy, for example
`Permissions.Identity.Roles.Read` and `Permissions.Compendium.Factions.Read`.

`GET /api/v1/claims/permissions` returns `{ "type": "permission", "items": [...] }`.
Items include `code`, `displayName`, `moduleCode`, `moduleDisplayName`,
`resourceCode` and `resourceDisplayName`. The catalog requires permission to
create or update users or roles.

User and role requests assign `{ type, value: item.code }` through `claims`.
Only `permission` claims with known catalog values can be assigned. Other claim
types and unknown permission values return HTTP 400.
Administrative use cases require their corresponding permissions. Resource lookups
require the corresponding read permission. Authentication and OAuth flows use their
own session and protocol checks.
`/connect/authorize` checks only user availability without loading roles or claims;
`/connect/token` loads current user and role claims when issuing tokens.

Changes to user permissions, role assignments, role permissions or role names
invalidate affected access tokens while retaining authorization grants and refresh
tokens. Refresh issues new access and ID tokens with current claims. Security stamps
still reject stale access tokens issued concurrently with a permission change.
Blocking, deleting or unconfirming a user continues to revoke their sessions.
Previously revoked refresh tokens and authorization grants are never reactivated.

`RemoveNonPermissionClaims` deletes all user and role claims except `permission`.
Its rollback cannot reconstruct deleted assignments.
The `/api/v1/claims/sections` endpoint and `sectionCode` catalog field are removed;
permission codes remain unchanged. Deploy this API and its migration before the
matching frontend, then sign in again to obtain permissions in the ID token.

## Request Validation

Request DTO constructors and nullable annotations define the JSON contract and
OpenAPI required fields. Optional constructor parameters must have explicit defaults.
FluentValidation and domain factories validate field values; request DTOs do not
use DataAnnotations validation attributes.

User creation and updates require a non-null `status`. The domain factory rejects
blank or unknown statuses. OpenAPI does not automatically export FluentValidation
rules, including status restrictions, as schema constraints.

EF repository concurrency exceptions handled by the mediator pipeline return HTTP 409
with Problem Details. Reload the affected entity before retrying the operation.

## Token Validation

Protected API endpoints validate Bearer tokens through HTTP introspection using
`OpenIddictValidationOptions`. Set `Issuer` to the Identity server's issuer and
`Audiences` and `ClientId` to `tactical-heroes-service`, matching `Identity:Provider:Audience`.
The existing confidential service client handles introspection and retains its
`client_credentials` and token exchange grants. The public `tactical-heroes-web`
client handles user login and refresh; no additional client is seeded.

Deployed environments load the issuer and credentials from OpenBao at
`secret/applications/tactical-heroes-api/<environment>`. Set
`OpenIddictValidationOptions__Issuer` to the same URL as `Identity__Provider__Issuer`
and use the existing service client's secret for both keys:

```text
OpenIddictValidationOptions__ClientSecret
Identity__Provider__Clients__1__ClientSecret
```

For local development, set the corresponding configuration keys with .NET User
Secrets. Each protected API request
contacts Identity, so token revocation takes effect on the next request and Identity
must be reachable.

Introspection uses OpenIddict's standard HTTP handlers. In OpenIddict 7.7.1, cancellation
during an outgoing introspection request can produce 500/Error; the
[upstream fix](https://github.com/openiddict/openiddict-core/commit/77d82cd7e65959ee6486c3288a2beb8a090f6b5e)
is pending a stable release.

## OpenIddict Certificates

Store separate signing/encryption certificates as Base64 PFX with passwords in OpenBao at
`secret/applications/tactical-heroes-api/<environment>` (`development` or `production`),
shared by that environment's API replicas:

```text
Identity__Provider__SigningCertificates__0__PfxBase64
Identity__Provider__SigningCertificates__0__Password
Identity__Provider__EncryptionCertificates__0__PfxBase64
Identity__Provider__EncryptionCertificates__0__Password
```

Never commit PFX data or passwords.

Configured certificates take precedence. Development certificates are a fallback only
when both lists are empty in Development, Test, or tooling without a host environment.
Other environments require both lists; partial or invalid configuration fails startup.

For rotation, add certificates at the next index and retain old ones until their tokens
expire. Refresh ExternalSecrets and restart pods after changes. The initial switch
may require users to sign in again.

## File Storage Keys

FileManager generates and persists each file's storage key at creation:
`avatar/{fileId}` or `personal/{userId}/{fileId}`. Renaming or moving a file
does not change its key. Folder hierarchy and display names remain database metadata;
the storage adapter adds the environment prefix separately.

FileManager registers `PANiXiDA.Core.Infrastructure.Storage.S3` as `IFileStorage`.
The host's `appsettings.json` contains the complete mock configuration under
`FileManager:AWS` and `FileManager:S3Storage`. Replace the endpoint, bucket, region,
and credentials before using storage. Credentials can be overridden with
`FileManager__S3Storage__AccessKey` and `FileManager__S3Storage__SecretKey`.
The base prefix is `production`; `appsettings.Development.json` sets `development`.

## File Upload Reconciliation

Core Wolverine runs `ReconcileFileUploadsCommand` every five minutes for all file
types. It completes pending uploads with valid S3 metadata, expires missing or
invalid uploads, and retries S3 deletion before soft-deleting records. Recently
soft-deleted files are checked for late objects; storage errors are retried.

Schedule: `FileManager:Schedules:ReconcileFileUploadsCommand` (`*/5 * * * *`, UTC).
Settings under `FileManager:UploadReconciliation` default to `MinimumAge` = 15 minutes,
`ExpirationAge` = one day, `DeletedFileRecheckWindow` = one day after `DeletedAt`,
and `BatchSize` = 100 (1–1000).

Where automatic Wolverine schema updates are disabled, run the host's JasperFx
`db-apply` before startup; the EF migrator does not manage Wolverine tables.
Ready files are not scanned. Configure incomplete multipart cleanup separately
through the S3 bucket's `AbortIncompleteMultipartUpload` lifecycle policy.

For each new presigned upload URL, send every header from `RequiredHeaders`
with the PUT. The signed operation ID identifies writes from that specific URL.
The worker checks the key three times after URL expiry. Under
`FileManager:VersionReconciliation`, `InitialDelay` defaults to 15 minutes and
`RecheckInterval` to 6 hours. Each check removes only unconfirmed current
versions from that URL while the same file and key remain ready and the
confirmed version still exists. Checks stop at another operation's version.
Allow enough time before S3 expires noncurrent versions. A PUT that finishes
after all three checks or prolonged worker downtime can still leave a replay.

## Repository Layout

- `src/Modules/<ModuleName>/` contains each business module and its Contracts, Domain,
  Application, Infrastructure, and Presentation projects.
- `src/PANiXiDA.TacticalHeroes.Host/` contains the API host and module wiring.
- `src/PANiXiDA.TacticalHeroes.Common/` contains shared application code.
- `tests/Modules/<ModuleName>/` mirrors the business modules and contains their
  unit, integration, and functional tests.
- `tests/` also contains architecture tests, Common unit tests, and shared test infrastructure.
- `tools/` - service tooling, including the EF migrator.
- `deploy/helm/` - Helm deployment values.

## Initialization Notes

This repository was created from the PANiXiDA .NET backend template. Template
packaging files and repository-only examples have been removed. Project,
namespace, Helm, Docker, and CI names were initialized for Tactical Heroes API.
