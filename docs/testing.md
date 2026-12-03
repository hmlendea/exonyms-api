# Testing

## Overview

The Exonyms API uses a comprehensive unit testing strategy with **NUnit** as the test framework and **Moq** for mocking dependencies. Tests cover all service-layer components including the core `ExonymsService`, name processors, and data gatherers.

## Test Project Structure

Architecture tests live in the dedicated [ExonymsAPI.ArchitectureTests project](../ExonymsAPI.ArchitectureTests/ExonymsAPI.ArchitectureTests.csproj), using NUnit and ArchUnit.NET. They run with `dotnet test ExonymsAPI.sln` or `dotnet test ExonymsAPI.ArchitectureTests/ExonymsAPI.ArchitectureTests.csproj`.

The architecture suite checks:
- Presentation delegates through service contracts instead of using gatherers, processors, or clients directly.
- Orchestration uses injected interfaces and does not access HTTP or ASP.NET Core directly.
- Gatherers, processors, clients, and models preserve their documented inward dependency boundaries.
- Models and processors remain isolated from inappropriate framework and infrastructure dependencies.
- Production project declarations and compiled assembly references exclude test dependencies and do not expose internals.

The production application is a single assembly, loaded once for the architecture suite. Namespace rules model its existing components rather than assuming separate Domain, Application, and Infrastructure projects. Presentation may use service models for response mapping, as the current controller does. Each production-component selector must match types; forbidden external namespaces may be absent. Project-reference checks independently guard the current single-production-project structure.

```
ExonymsAPI.UnitTests/
├── ExonymsAPI.UnitTests.csproj
│   ├── Client/
│   │   ├── TransliterationAPI/
│   │   │   └── TransliterationApiClientTests.cs
│   │   └── WikiData/
│   │       ├── RecordingHttpMessageHandler.cs
│   │       ├── SequencedHttpMessageHandler.cs
│   │       ├── StubHttpMessageHandler.cs
│   │       └── WikiDataClientTests.cs
└── Service/
    ├── Constructors/
    │   └── NameConstructorTests.cs
    ├── Gatherers/
    │   ├── GeoNamesGathererTests.cs
    │   └── WikiDataGathererTests.cs
    ├── Models/
    │   ├── LocationTests.cs
    │   └── NameTests.cs
    ├── ExonymsServiceTests.cs
    └── NameNormaliserTests.cs
```

## Test Framework

| Component | Version | Purpose |
|-----------|---------|---------|
| NUnit | 5.0.0 | Test framework |
| NUnit3TestAdapter | 6.4.0 | VS Test Platform adapter |
| Moq | 4.21.0 | Mocking framework |
| Microsoft.NET.Test.Sdk | 18.12.0 | Test runner infrastructure |
| TngTech.ArchUnitNET.NUnit | 0.13.5 | Architecture fitness tests |

## Test Categories

### 1. Service Layer Tests

#### ExonymsServiceTests

**File**: `ExonymsAPI.UnitTests/Service/ExonymsServiceTests.cs`

**Coverage**:
- `Gather()` method orchestration
- Merge logic (WikiData precedence)
- Construction (gmh from de)
- Fallbacks (13 language groups)
- Deduplication
- Sorting
- Blank and null identifier handling
- Gatherer invocation order

**Key Test Cases**:
- Merging with WikiData precedence
- Construction of gmh names
- Fallback synthesis for 13 language groups
- Fallback comment provenance and target-language-first transliteration
- Existing fallback targets are preserved
- Removal of redundant exonyms, including a case-sensitive comparison guard
- Alphabetical sorting by language code
- `` when neither or only blank identifiers are supplied

**Mocking Strategy**:
```csharp
var wikiDataGatherer = new Mock<IWikiDataGatherer>();
var geoNamesGatherer = new Mock<IGeoNamesGatherer>();
var transliterationApiClient = new Mock<ITransliterationApiClient>();
var nameNormaliser = new Mock<INameNormaliser>();
var nameConstructor = new Mock<INameConstructor>();

var service = new ExonymsService(
    wikiDataGatherer.Object,
    geoNamesGatherer.Object,
    transliterationApiClient.Object,
    nameNormaliser.Object,
    nameConstructor.Object);
```

#### NameNormaliserTests

**File**: `ExonymsAPI.UnitTests/Service/NameNormaliserTests.cs`

**Coverage**:
- Generic pattern removal (suffixes, prefixes, quotes, XML tags)
- Language-specific normalisation (50+ languages)
- Category-specific patterns (City, County, River, etc.)
- Whitespace and dash cleanup

**Key Test Cases**:
- Removal of administrative suffixes
- Normalisation of "of" words in multiple languages
- Additional language rule coverage (`ang`, `gmh`, `kaa`, `lt`, `cdo`, `zh-hans`)
- Handling of empty/null inputs
- A name that becomes empty after language-specific removal yields an empty string
- Whitespace trimming

#### NameConstructorTests

**File**: `ExonymsAPI.UnitTests/Service/Constructors/NameConstructorTests.cs`

**Coverage**:
- German Middle High German (gmh) construction from German (de)
- 70+ transformation rules

**Key Test Cases**:
- Basic gmh transformations
- Edge cases in rule application
- Preservation of non-applicable characters
- Custom transformation dictionaries via `ApplyTransformations`
- Repeated pattern occurrences are all replaced
- Empty transformation dictionaries leave the name unchanged

### 2. Gatherer Tests

#### GeoNamesGathererTests

**File**: `ExonymsAPI.UnitTests/Gatherers/GeoNamesGathererTests.cs`

**Coverage**:
- XML parsing
- Language code filtering
- Username rotation
- Name processing pipeline

**Key Test Cases**:
- Parsing valid GeoNames XML
- Filtering ignored language codes (`link`, `unlc`, `wkdt`)
- Handling missing alternate names
- Transliteration integration

#### WikiDataClientTests

**Files**: `ExonymsAPI.UnitTests/Client/WikiData/WikiDataClientTests.cs`, `ExonymsAPI.UnitTests/Client/WikiData/*HttpMessageHandler.cs`

**Coverage**:
- Canonical EntityData URI construction and raw JSON return
- Fresh-cache hits and disabled/expired cache behaviour
- ETag conditional requests and `304 Not Modified` reuse
- ETag preservation when a `304` omits the header
- Changed entity replacement and new ETag propagation
- Cached fallback on exhausted `429` responses
- `429` propagation without a cache entry
- `Retry-After` delta and HTTP-date handling, including past dates
- Retry-delay capping when `Retry-After` exceeds `MaxRetryDelaySeconds`, including the disabled cap
- Negative-cache suppression within the configured window and retry after expiry
- Disabled negative caching (`0` and negative values)
- Clearing of negative-cache state after a later successful fetch
- Exponential-backoff fallback when `Retry-After` is absent
- Non-success status propagation for 400, 404, 429, 500 and 502
- Positive, zero and negative outbound throttle settings
- Concurrent fetches for the same entity deduplicated into one origin request, including failure propagation and post-failure retry
- Multiple entity identifier URI values

#### WikiDataGathererTests

**File**: `ExonymsAPI.UnitTests/Service/Gatherers/WikiDataGathererTests.cs`

**Coverage**:
- JSON parsing and default-name extraction/normalisation
- Label extraction, transliteration and normalisation
- Empty labels and labels without English defaults
- Sitelink suffix removal for wiki, news, quote, source and voyage
- Sitelink transliteration, duplicate-language handling and empty values
- Client identifier forwarding
- Success and failure logging, including exception rethrow

## Test Data

### Standard Test Values

Tests use consistent test data following standard conventions:

| Entity | GeoNames ID | WikiData ID | Default Name |
|--------|-------------|-------------|--------------|
| Al Hoceima | 310350 | Q310350 | Al Hoceima |
| Moscow | 435181 | Q123456 | Moscow |
| Berlin | 2950159 | Q64 | Berlin |

### Language Codes Used in Tests

- `en` (English)
- `de` (German)
- `fr` (French)
- `ar` (Arabic)
- `ru` (Russian)
- `es` (Spanish)
- `gmh` (German Middle High German)

## Test Execution

### Running Tests

```bash
# From repository root
dotnet test

# From test project directory
cd ExonymsAPI.UnitTests
dotnet test

# With verbose output
dotnet test --verbosity normal

# Filter by test name
dotnet test --filter "FullyQualifiedName~ExonymsService"

# Filter by category
dotnet test --filter "Category=Unit"
```

### CI Integration

**File**: `.github/workflows/dotnet.yml`

```yaml
- name: Test
  run: dotnet test --no-build --verbosity normal
```

Tests run as part of CI pipeline on every push and pull request.

## Integration Tests

### Overview

Integration tests live in the dedicated [ExonymsAPI.IntegrationTests project](../ExonymsAPI.IntegrationTests/ExonymsAPI.IntegrationTests.csproj), using NUnit, FluentAssertions, and Microsoft.AspNetCore.Mvc.Testing. They run with `dotnet test ExonymsAPI.sln` or `dotnet test ExonymsAPI.IntegrationTests/ExonymsAPI.IntegrationTests.csproj`.

The integration suite validates the full HTTP pipeline including:
- Controller routing and model binding
- Request validation (at least one identifier required)
- External dependency mocking (GeoNames, WikiData, Transliteration)
- Response signing (HMAC-SHA256)
- Error handling middleware

### Test Project Structure

```
ExonymsAPI.IntegrationTests/
├── ExonymsAPI.IntegrationTests.csproj
├── ExonymsApiFactory.cs
├── ExonymsControllerCorsTests.cs
├── ExonymsControllerIntegrationTests.cs
├── ExonymsFailureHandlingTests.cs
├── ExonymsResponseContractTests.cs
├── QueuedCountingHttpMessageHandler.cs
├── WikiDataApiFactory.cs
└── WikiDataCachingIntegrationTests.cs
```

### Test Framework

| Component | Version | Purpose |
|-----------|---------|---------|
| NUnit | 5.0.0 | Test framework |
| NUnit3TestAdapter | 6.4.0 | VS Test Platform adapter |
| FluentAssertions | 8.11.0 | Assertion library |
| Microsoft.AspNetCore.Mvc.Testing | 10.0.15 | WebApplicationFactory for integration testing |
| Moq | 4.21.0 | Mocking framework |

### ExonymsApiFactory

**File**: `ExonymsAPI.IntegrationTests/ExonymsApiFactory.cs`

Custom `WebApplicationFactory<Program>` that:
- Removes the production `Startup` class
- Registers controllers with `AddApplicationPart`
- Manually registers configuration settings (`SecuritySettings`, `TransliterationSettings`, `NuciLoggerSettings`)
- Calls `AddCustomServices()` to register application services
- Forces the `Production` environment so the developer exception page is not mounted and failures flow through the exception-handling middleware
- Replaces the real `IWikiDataGatherer` with the real `WikiDataGatherer`
- Injects a test `IWikiDataClient` using a controllable `HttpMessageHandler`
- Configures cache duration, retry count and throttle rate per test
- Uses a real HTTP pipeline and the production exception-handling middleware
- Replaces only transliteration with a deterministic mock
- Configures middleware pipeline: exception handling, routing, authorization, controller mapping

### WikiDataCachingIntegrationTests

**Files**: `ExonymsAPI.IntegrationTests/WikiDataCachingIntegrationTests.cs`, `WikiDataApiFactory.cs`, `QueuedCountingHttpMessageHandler.cs`

**Coverage**:
- Real controller → service → gatherer → `WikiDataClient` pipeline
- Fresh in-memory cache prevents duplicate origin requests
- `304 Not Modified` returns the cached value
- Changed origin entity replaces cached data
- Uncached upstream 429 and non-success responses become service dependency errors
- Stale cached data is returned during a rate-limit response
- Successful cached responses include the HMAC signature

### ExonymsControllerIntegrationTests

**File**: `ExonymsAPI.IntegrationTests/ExonymsControllerIntegrationTests.cs`

**Coverage**:
- Empty request → 400 Bad Request
- Only GeoNamesId → 200 OK with GeoNames exonyms
- Only WikiDataId → 200 OK with WikiData exonyms
- Both IDs → 200 OK with merged exonyms
- Invalid GeoNamesId → 200 OK with empty result

**Assertion Strategy**: Tests assert raw JSON strings rather than deserialising to `GetExonymsResponse` because the `Name` model uses a parameterised constructor incompatible with `System.Text.Json` deserialisation.

### ExonymsResponseContractTests

**File**: `ExonymsAPI.IntegrationTests/ExonymsResponseContractTests.cs`

**Coverage**:
- JSON content type on successful responses
- Success metadata (`success`, `code`, `message`) on successful responses
- `count` matching the number of `names` entries
- Alphabetical ordering of the `names` language keys
- Presence of `originalValue` and `value` on every name entry
- Default-name selection per identifier combination
- HMAC signature determinism for repeated identical requests
- HMAC signature divergence for different locations
- Error metadata (`success`, `code`, `message`, absent `hmac`) on missing identifiers
- Blank identifier handling (empty, whitespace, and paired blanks) → 400 Bad Request

**Key Test Cases**:
```csharp
[Test]
public async Task GivenBothIdentifiers_WhenGettingExonyms_ThenNamesAreAlphabeticallyOrdered()
{
    JsonNode body = await ReadBodyAsync(BothIdentifiersPath);
    string[] languages = body["names"]!.AsObject().Select(name => name.Key).ToArray();
    languages.Should().BeInAscendingOrder(StringComparer.Ordinal);
}

[Test]
public async Task GivenTheSameRequest_WhenRepeated_ThenTheSignatureIsIdentical()
{
    JsonNode firstBody = await ReadBodyAsync(BothIdentifiersPath);
    JsonNode secondBody = await ReadBodyAsync(BothIdentifiersPath);
    secondBody["hmac"]!.GetValue<string>().Should().Be(firstBody["hmac"]!.GetValue<string>());
}

[TestCase("/exonyms?geoNamesId=")]
[TestCase("/exonyms?wikiDataId=")]
[TestCase("/exonyms?geoNamesId=&wikiDataId=")]
[TestCase("/exonyms?geoNamesId=%20&wikiDataId=%20")]
public async Task GivenBlankIdentifiers_WhenGettingExonyms_ThenReturnsBadRequest(string requestUri)
{
    using HttpResponseMessage response = await client.GetAsync(requestUri);
    response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
}
```

### ExonymsFailureHandlingTests

**File**: `ExonymsAPI.IntegrationTests/ExonymsFailureHandlingTests.cs`

**Coverage**:
- Gatherer failures → 500 Internal Server Error with error metadata
- Unknown route → 404 Not Found
- Unsupported HTTP method → 405 Method Not Allowed
- Case-insensitive route matching (`/exonyms` and `/Exonyms`)

**Key Test Cases**:
```csharp
[TestCase("/exonyms?geoNamesId=613")]
[TestCase("/exonyms?geoNamesId=873")]
[TestCase("/exonyms?wikiDataId=Q613")]
public async Task GivenAFailingGatherer_WhenGettingExonyms_ThenReturnsInternalServerError(string requestUri)
{
    using HttpResponseMessage response = await client.GetAsync(requestUri);
    response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
    response.Content.Headers.ContentType!.MediaType.Should().Be("application/json");
}
```

### Running Integration Tests

```bash
# From repository root
dotnet test ExonymsAPI.IntegrationTests/ExonymsAPI.IntegrationTests.csproj

# With verbose output
dotnet test ExonymsAPI.IntegrationTests/ExonymsAPI.IntegrationTests.csproj --verbosity normal
```

### Security Testing

**File**: `.github/workflows/security.yml`

```yaml
- name: Check for vulnerable packages
  run: dotnet list package --vulnerable --include-transitive

- name: Run CodeQL Analysis
  uses: github/codeql-action/init@v4
  with:
    languages: csharp

- name: Perform CodeQL Analysis
  uses: github/codeql-action/analyze@v4
```

Security scans run on every push, pull request, and weekly schedule. They include:
- **Dependency vulnerability scanning** Checks all NuGet packages (including transitive dependencies) for known vulnerabilities.
- **CodeQL static analysis** Performs semantic code analysis for C# to detect security anti-patterns, injection flaws, and other code-level vulnerabilities.

Results are published to the [Security](https://github.com/hmlendea/exonyms-api/security) tab and the [Actions](https://github.com/hmlendea/exonyms-api/actions/workflows/security.yml) workflow page.

## Mocking Strategy

### Interfaces Mocked

| Interface | Purpose | Mocked In |
|-----------|---------|-----------|
| `IExonymsService` | Core service | Controller tests (if any) |
| `IGeoNamesGatherer` | GeoNames data gathering | Service tests |
| `IWikiDataGatherer` | WikiData data gathering | Service tests |
| `ITransliterationApiClient` | Transliteration API | Gatherer tests, Service tests |
| `INameNormaliser` | Name normalisation | Gatherer tests, Service tests |
| `INameConstructor` | Name construction | Service tests |

### Mock Patterns

```csharp
// Setup return value
wikiDataGatherer
    .Setup(x => x.Gather(It.IsAny<string>()))
    .ReturnsAsync(location);

// Setup with specific parameter
geoNamesGatherer
    .Setup(x => x.Gather(It.Is<int>(id => id == 310350)))
    .ReturnsAsync(location);

// Verify call
transliterationApiClient
    .Verify(x => x.Transliterate("ru", "Москва"), Times.Once);
```

## Test Coverage

### Covered Components

| Component | Coverage | Notes |
|-----------|----------|-------|
| ExonymsService | High | All pipeline steps tested |
| NameNormaliser | High | Regex patterns tested |
| NameConstructor | High | gmh rules tested |
| GeoNamesGatherer | Medium | XML parsing tested |
| WikiDataGatherer | Medium | JSON parsing tested |
- `ExonymsController` → WikiData cache and transport integration coverage
- `WikiDataClient` → cache, ETag, retry and throttle branch coverage
- `WikiDataGatherer` → parsing, labels, sitelinks and logging branch coverage

### Coverage Gaps

| Component | Gap | Recommendation |
|-----------|-----|----------------|
| External APIs | Contract drift | Add contract tests with recorded HTTP responses |
| Middleware | Partial | Add tests for scanner protection and request logging |## Test Quality Standards

### Naming Convention

```
MethodName_StateUnderTest_ExpectedBehavior
```

**Examples**:
- `Gather_WithBothIds_WikiDataTakesPrecedence`
- `Gather_WithMissingGeoNamesId_UsesWikiDataOnly`
- `Normalise_WithAdministrativeSuffix_RemovesSuffix`

### Assertion Style

Uses **FluentAssertions** for readable assertions:

```csharp
result.DefaultName.Should().Be("Al Hoceima");
result.Names.Should().ContainKey("de");
result.Names["de"].Value.Should().Be("Alhucemas");
result.Names["gmh"].Comment.Should().Contain("Constructed");
```

### Test Isolation

- Each test creates fresh mocks
- No shared state between tests
- Tests are independent and order-independent

## Continuous Integration

### CI Pipeline

**File**: `.github/workflows/dotnet.yml`

```yaml
jobs:
  build:
    runs-on: ubuntu-latest
    steps:
      - Checkout
      - Determine the .NET version
      - Setup .NET
      - Restore
      - Build
      - Test
```

### Quality Gates

- All tests must pass
- No test failures allowed in CI
- Code coverage threshold (if configured)

## Test Maintenance

### Adding New Tests

1. Identify the component to test
2. Create or update test file in appropriate directory
3. Mock dependencies using Moq
4. Write test following naming convention
5. Use FluentAssertions for assertions
6. Run tests locally before committing

### Updating Existing Tests

- Update test data when domain models change
- Add new test cases for new functionality
- Remove obsolete tests
- Maintain test coverage

## Test Dependencies

### NuGet Packages

| Package | Version | Purpose |
|---------|---------|---------|
| NUnit | 5.0.0 | Test framework |
| NUnit3TestAdapter | 6.4.0 | VS Test Platform adapter |
| Moq | 4.21.0 | Mocking |
| Microsoft.NET.Test.Sdk | 18.12.0 | Test runner |
| TngTech.ArchUnitNET.NUnit | 0.13.5 | Architecture fitness tests |

### Test Project Configuration

**File**: `ExonymsAPI.UnitTests/ExonymsAPI.UnitTests.csproj`

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <IsPackable>false</IsPackable>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.*" />
    <PackageReference Include="NUnit" Version="3.*" />
    <PackageReference Include="Moq" Version="4.*" />
    <PackageReference Include="FluentAssertions" Version="6.*" />
    <PackageReference Include="coverlet.collector" Version="3.*" />
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="..\ExonymsAPI\ExonymsAPI.csproj" />
  </ItemGroup>
</Project>
```

## Testing Best Practices

### Do

- Test one behaviour per test
- Use descriptive test names
- Mock external dependencies
- Test edge cases and error scenarios
- Keep tests fast and isolated

### Don't

- Don't test implementation details
- Don't use hardcoded external API responses
- Don't share state between tests
- Don't test framework behaviour (NuciAPI, ASP.NET Core)

## Related Documentation

- [Architecture](../architecture.md)
- [Components: Application Services](../components/application-services.md)
- [Error Handling](../error-handling.md)
- [Build and Deployment](../build-and-deployment.md)
- [Change Guide](../change-guide.md)