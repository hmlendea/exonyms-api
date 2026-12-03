# Configuration

## Configuration Schema

### appsettings.json Structure

```json
{
  "transliterationSettings": {
    "transliterationApiBaseUrl": "string (required)"
  },
  "securitySettings": {
    "hmacSigningKey": "string (required)"
  },
  "wikiDataSettings": {
    "maxRetries": "integer (default: 3)",
    "maxRetryDelaySeconds": "number (default: 60)",
    "requestsPerSecond": "number (default: 1)",
    "cacheDurationSeconds": "integer (default: 86400)"
  },
  "nuciLoggerSettings": {
    "logFilePath": "string (default: logfile.log)",
    "isFileOutputEnabled": "boolean (default: true)"
  }
}
```

### Settings Classes

| Class | Namespace | Properties |
|-------|-----------|------------|
| `TransliterationSettings` | `ExonymsAPI.Configuration` | `TransliterationApiBaseUrl` (string) |
| `SecuritySettings` | `ExonymsAPI.Configuration` | `HmacSigningKey` (string) |
| `WikiDataSettings` | `ExonymsAPI.Configuration` | `MaxRetries` (int, default `3`), `MaxRetryDelaySeconds` (double, default `60`), `NegativeCacheDurationSeconds` (double, default `60`), `CacheFilePath` (nullable string), `RequestsPerSecond` (double, default `1`), `CacheDurationSeconds` (int, default `86400`) |
| `NuciLoggerSettings` | `NuciLog.Configuration` | `LogFilePath` (string), `IsFileOutputEnabled` (bool) |

## Configuration Sources & Precedence

1. **appsettings.json** (base)
2. **appsettings.Development.json** (development overrides)
3. **Environment variables** (prefix: `EXONYMSAPI_` or standard ASP.NET Core)
4. **Command line arguments**
5. **User secrets** (development only)

ASP.NET Core configuration builder applies in order; later sources override earlier.

## Required Configuration

| Setting | Source | Description |
|---------|--------|-------------|
| `TransliterationSettings:TransliterationApiBaseUrl` | appsettings.json / env | Base URL for transliteration API (e.g., `https://api.nucilandia.ro/translit`) |
| `SecuritySettings:HmacSigningKey` | appsettings.json / env / secrets | HMAC-SHA256 signing key for response integrity |

## Optional Configuration

| Setting | Default | Description |
|---------|---------|-------------|
| `NuciLoggerSettings:LogFilePath` | `logfile.log` | Path to log file (relative to working directory) |
| `NuciLoggerSettings:IsFileOutputEnabled` | `true` | Enable file logging sink |
| `WikiDataSettings:MaxRetries` | `3` | Retries performed after a WikiData HTTP 429 before the failure is surfaced; each retry honours the `Retry-After` header, falling back to exponential backoff with jitter |
| `WikiDataSettings:MaxRetryDelaySeconds` | `60` | Upper bound in seconds applied to the delay before each WikiData retry; an excessive `Retry-After` value is capped to this value (values `<= 0` disable the cap) |
| `WikiDataSettings:NegativeCacheDurationSeconds` | `60` | Suppression window after an exhausted WikiData HTTP 429; repeated requests for the same uncached entity fail fast without contacting the origin (values `<= 0` disable negative caching) |
| `WikiDataSettings:CacheFilePath` | unset | Path of a file-backed WikiData entity cache that survives restarts, persisted through the NuciDAL JSON repository; when unset, the cache stays in memory |
| `WikiDataSettings:RequestsPerSecond` | `1` | Maximum outbound WikiData requests per second, enforced across the process by the shared `WikiDataClient` throttle (values `<= 0` disable throttling) |
| `WikiDataSettings:CacheDurationSeconds` | `86400` | Lifetime in seconds of a cached WikiData entity response before it is revalidated with the origin using its entity tag (values `<= 0` disable the fresh-cache fast path) |

## Configuration Binding

In `ServiceCollectionExtensions.AddConfigurations()`:

```csharp
TransliterationSettings transliterationSettings = new();
SecuritySettings securitySettings = new();
WikiDataSettings wikiDataSettings = new();
NuciLoggerSettings nuciLoggerSettings = new();

configuration.Bind(nameof(TransliterationSettings), transliterationSettings);
configuration.Bind(nameof(SecuritySettings), securitySettings);
configuration.GetSection(WikiDataSettings.SectionName).Bind(wikiDataSettings);
configuration.Bind(nameof(NuciLoggerSettings), nuciLoggerSettings);

services.AddSingleton(transliterationSettings);
services.AddSingleton(securitySettings);
services.AddSingleton(nuciLoggerSettings);
```

- Uses `IConfiguration.Bind()` with section name matching class name
- Registered as singletons for DI injection

## Environment-Specific Values

### Development (appsettings.Development.json)
- Typically overrides `NuciLoggerSettings:LogFilePath` or disables file output
- May use local transliteration endpoint

### Production
- `SecuritySettings:HmacSigningKey` **must** be set via environment variable or secrets manager
- `TransliterationSettings:TransliterationApiBaseUrl` points to production transliteration service
- `NuciLoggerSettings:IsFileOutputEnabled` typically `true` with persistent volume

## Secrets Management

**Never commit real secrets to source control.**

- `appsettings.json` contains placeholder: `[[EXONYMS_API_HMAC_SIGNING_KEY]]`
- Production key injected via:
  - Environment variable: `EXONYMSAPI_SecuritySettings__HmacSigningKey`
  - Azure Key Vault / AWS Secrets Manager / HashiCorp Vault
  - Kubernetes secrets
  - Docker secrets

## Validation

No explicit validation at startup. Missing configuration results in:
- `null` or default values in settings objects
- Runtime failures when settings are accessed (e.g., `ArgumentNullException` in `TransliterationApiClient` constructor)
- HMAC signing fails with empty key

**Recommendation**: Add startup validation in `Program.cs` or `Startup.ConfigureServices()`.

## Configuration Consumers

| Setting | Consumers |
|---------|-----------|
| `TransliterationApiBaseUrl` | `TransliterationApiClient` (via `NuciApiClient` constructor) |
| `HmacSigningKey` | `ExonymsController` → `GetExonymsResponse.SignHMAC()` |
| `WikiDataSettings.MaxRetries` | `WikiDataClient` (retry count after `429`) |
| `WikiDataSettings.MaxRetryDelaySeconds` | `WikiDataClient` (retry-delay cap) |
| `WikiDataSettings.RequestsPerSecond` | `WikiDataClient` (outbound throttle) |
| `WikiDataSettings.CacheDurationSeconds` | `WikiDataClient` (entity cache revalidation window) |
| `NuciLoggerSettings` | `NuciLogger` (via `NuciLog` package internals) |

## Runtime Configuration Changes

- **Not supported**: Settings are bound at startup, registered as singletons
- **To change**: Restart application (or implement `IOptionsMonitor`/`IOptionsSnapshot` for hot reload)
- **Logging level**: Can be changed at runtime via NuciLog API if exposed