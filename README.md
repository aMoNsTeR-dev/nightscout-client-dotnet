# NightscoutClientDotNet

.NET REST API client library for [Nightscout](https://nightscout.github.io/) (API v1 and v3), plus a Windows WPF system tray utility (`NightscoutTrayWatcher`).

## Solution Structure

- **`NightscoutClientDotNet`** (`netstandard2.1;net10.0`): Zero-external-dependency (on .NET 10) `HttpClient`-based REST API client supporting Nightscout API v1 and v3.
- **`NightscoutTrayWatcher`** (`net10.0-windows7.0`): Windows WPF system tray application that polls Nightscout and renders the latest glucose reading as a crisp, color-coded tray icon.
- **`UnitTests`** (`net10.0`): MSTest unit tests (mocked HTTP) and optional live integration tests.

## Library Usage

### API v3 (Recommended)

```csharp
using NightscoutClientDotNet;
using NightscoutClientDotNet.Models;

using var client = new NightscoutRestApiV3Client(new NightscoutClientOptions
{
    BaseAddress = "https://your-nightscout.example",
    ApiKey = "your-access-token"
});

// Reads entries with automatic, thread-safe JWT authentication & refresh
IReadOnlyList<Entry> entries = await client.GetEntriesAsync(count: 10);
ServerStatus status = await client.GetStatusAsync();
IReadOnlyList<Treatment> treatments = await client.GetTreatmentsAsync(count: 5);
```

### API v1

```csharp
using NightscoutClientDotNet;
using NightscoutClientDotNet.Models;
using NightscoutClientDotNet.Models.Enums;

using var client = new NightscoutRestApiV1Client(new NightscoutClientOptions
{
    BaseAddress = "https://your-nightscout.example",
    AuthenticationType = ApiKeyType.ApiSecret, // or TokenInUrl / JwToken / None
    ApiKey = "your-api-secret",
    HashApiSecret = true // automatically hashes plain secrets with SHA-1
});

IReadOnlyList<Entry> entries = await client.GetEntriesAsync(count: 5);
```

### Client Options

| Property | Default | Description |
| --- | --- | --- |
| `BaseAddress` | `""` | Base URL of your Nightscout instance (trailing slashes are trimmed). |
| `AuthenticationType` | `ApiKeyType.None` | Authentication mode (`None`, `ApiSecret`, `TokenInUrl`, `JwToken`). |
| `ApiKey` | `""` | API secret, access token, or JWT token. |
| `HashApiSecret` | `true` | Automatically SHA-1 hashes plain `ApiSecret` values for API v1 (skipped if already a 40-char hex string). |
| `IgnoreSslErrors` | `false` | Opt-in flag to allow self-signed certificates. Keep `false` in production. |
| `Timeout` | `30s` | HTTP request timeout when the client creates its own `HttpClient`. |

### Error Handling

Non-success HTTP responses and invalid JSON payloads throw `NightscoutApiException` with `StatusCode` and `ResponseBody` properties instead of silently returning empty lists.

## NightscoutTrayWatcher Configuration

Settings are stored at `%AppData%\NightscoutTrayWatcher\appsettings.json` and logs at `%AppData%\NightscoutTrayWatcher\app.log`. API keys are encrypted at rest on Windows using DPAPI (`ProtectedData`).

Right-click the tray icon to:
- **Refresh now**
- **Open Nightscout** (also triggered by double-clicking the icon)
- **Settings...** (URL, API version, auth type, API key, polling interval, thresholds, stale timeout, `mg/dL` vs `mmol/L`, light/dark icon theme, SSL option)
- **Exit**

## Building & Testing

```bash
# Build the whole solution (works on Linux/macOS too with EnableWindowsTargeting)
dotnet build NightscoutClientDotNet.sln -p:EnableWindowsTargeting=true --configuration Release

# Run isolated unit tests (no Nightscout server required)
dotnet test UnitTests/UnitTests.csproj --configuration Release --filter "TestCategory!=Integration"
```

### Running Integration Tests

1. Copy `unitTests.runsettings.example` to `unitTests.runsettings` (ignored by Git).
2. Fill in `nightscoutUrl` and `tokenInUrl`.
3. Run:

```bash
dotnet test UnitTests/UnitTests.csproj --settings unitTests.runsettings --filter "TestCategory=Integration"
```
