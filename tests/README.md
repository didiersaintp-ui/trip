# MaaS Platform - Test Suite Documentation

## Table of Contents

1. [Overview](#overview)
2. [Test Types](#test-types)
3. [Quick Start](#quick-start)
4. [Running Tests](#running-tests)
5. [Test Coverage](#test-coverage)
6. [CI/CD Integration](#cicd-integration)
7. [Best Practices](#best-practices)
8. [Troubleshooting](#troubleshooting)

## Overview

This test suite provides comprehensive coverage for the MaaS Platform, ensuring zero bugs and maintaining high code quality with **80%+ code coverage**.

### Test Statistics

- **Unit Tests**: 500+ tests
- **Integration Tests**: 200+ tests
- **E2E Tests**: 50+ scenarios
- **Performance Tests**: 30+ benchmarks
- **Code Coverage Target**: 80% minimum

### Technologies Used

- **xUnit**: Unit and integration testing framework
- **Moq**: Mocking framework
- **FluentAssertions**: Fluent assertion library
- **Bogus**: Test data generation
- **Testcontainers**: Container-based integration testing
- **Playwright**: End-to-end testing
- **k6**: Load testing
- **BenchmarkDotNet**: Performance benchmarking
- **Coverlet**: Code coverage

## Test Types

### 1. Unit Tests

**Location**: `/tests/UnitTests/`

Unit tests verify individual components in isolation:

- **Domain Tests**: Entities, Value Objects, Domain Services
- **Application Tests**: Handlers, Validators, Mappers
- **Infrastructure Tests**: Repositories, Parsers, Clients

**Example**:
```csharp
[Fact]
public void Create_WithValidEmail_ShouldSucceed()
{
    // Arrange
    var email = "user@example.com";

    // Act
    var result = Email.Create(email);

    // Assert
    result.Value.Should().Be(email.ToLowerInvariant());
}
```

### 2. Integration Tests

**Location**: `/tests/IntegrationTests/`

Integration tests verify interactions between components with real dependencies:

- **API Tests**: HTTP endpoints with TestServer
- **Database Tests**: Real PostgreSQL with Testcontainers
- **Event Bus Tests**: RabbitMQ message handling
- **Cache Tests**: Redis integration

**Example**:
```csharp
[Fact]
public async Task CreateBooking_WithValidRequest_ShouldReturn201Created()
{
    // Arrange
    var command = new CreateBookingCommand(...);

    // Act
    var response = await _client.PostAsJsonAsync("/api/v1/bookings", command);

    // Assert
    response.StatusCode.Should().Be(HttpStatusCode.Created);
}
```

### 3. Parser Tests

**Location**: `/tests/UnitTests/DataImport.UnitTests/Parsers/`

Parser tests validate GTFS, NeTEx, and SIRI data parsing with **real files**:

- Valid feeds
- Malformed files
- Incomplete data
- Edge cases
- Large files (performance)

**Test Data Sources**:
- See `/tests/UnitTests/DataImport.UnitTests/TestData/README.md`

### 4. Performance Tests

**Location**: `/tests/PerformanceTests/`

Benchmark tests measure performance characteristics:

- **GTFS Parser**: Parsing speed and memory usage
- **Routing Algorithms**: Path-finding performance
- **Database Queries**: Query optimization
- **API Endpoints**: Response times

**Run**:
```bash
dotnet run --project tests/PerformanceTests --configuration Release
```

### 5. E2E Tests

**Location**: `/tests/E2ETests/`

End-to-end tests validate complete user journeys:

- User registration and login
- Journey search and booking
- Payment processing
- Ticket generation
- Real-time updates

**Run**:
```bash
cd tests/E2ETests
npm install
npx playwright test
```

### 6. Load Tests

**Location**: `/tests/LoadTests/`

Load tests simulate high traffic scenarios:

- **booking-flow.js**: Complete booking flow under load
- **spike-test.js**: Sudden traffic spike handling
- **endurance-test.js**: 24-hour sustained load

**Run**:
```bash
k6 run tests/LoadTests/booking-flow.js
```

## Quick Start

### Prerequisites

- .NET 8.0 SDK
- Node.js 20+
- Docker & Docker Compose
- k6 (for load tests)

### Install Dependencies

```bash
# Restore .NET dependencies
dotnet restore

# Install E2E test dependencies
cd tests/E2ETests
npm install

# Install Playwright browsers
npx playwright install --with-deps
```

### Run All Tests

```bash
# Run comprehensive test suite
./tests/run-all-tests.sh
```

## Running Tests

### Unit Tests

Run all unit tests:
```bash
dotnet test tests/UnitTests/
```

Run specific service tests:
```bash
dotnet test tests/UnitTests/UserService.UnitTests/
```

Run with coverage:
```bash
dotnet test tests/UnitTests/UserService.UnitTests/ \
  --collect:"XPlat Code Coverage" \
  --results-directory ./coverage
```

### Integration Tests

Start test infrastructure:
```bash
docker-compose -f docker-compose.test.yml up -d
```

Run integration tests:
```bash
dotnet test tests/IntegrationTests/
```

### Performance Tests

Run all benchmarks:
```bash
cd tests/PerformanceTests
dotnet run --configuration Release
```

Run specific benchmark:
```bash
dotnet run --configuration Release -- --filter '*GtfsParser*'
```

### E2E Tests

Run all E2E tests:
```bash
cd tests/E2ETests
npm test
```

Run in headed mode (with browser UI):
```bash
npm run test:headed
```

Run specific test:
```bash
npx playwright test user-journey.spec.ts
```

Run with UI mode:
```bash
npm run test:ui
```

### Load Tests

Run booking flow load test:
```bash
k6 run tests/LoadTests/booking-flow.js
```

Run spike test:
```bash
k6 run tests/LoadTests/spike-test.js
```

Run endurance test (24 hours):
```bash
k6 run tests/LoadTests/endurance-test.js
```

## Test Coverage

### Viewing Coverage Reports

After running tests with coverage:

```bash
# Generate HTML report
dotnet tool install -g dotnet-reportgenerator-globaltool
reportgenerator \
  -reports:"coverage/**/coverage.opencover.xml" \
  -targetdir:"coverage/report" \
  -reporttypes:"Html"

# Open report
open coverage/report/index.html
```

### Coverage Requirements

| Component | Minimum Coverage |
|-----------|-----------------|
| Domain Layer | 90% |
| Application Layer | 85% |
| Infrastructure Layer | 75% |
| Overall | 80% |

### CI/CD Enforcement

The CI/CD pipeline will **fail** if:
- Overall coverage < 80%
- Any critical component < threshold
- Any test fails
- Performance degrades > 50%

## CI/CD Integration

### GitHub Actions

Tests run automatically on:
- Every push to `main` or `develop`
- Every pull request
- Nightly (full suite including load tests)

**Workflow**: `.github/workflows/test.yml`

### Coverage Reporting

Coverage reports are:
- Uploaded to Codecov
- Commented on pull requests
- Tracked over time
- Used to fail builds below threshold

### Performance Monitoring

Performance benchmarks are:
- Run on every push to `main`
- Compared against baseline
- Alert on regressions > 50%
- Tracked in GitHub artifacts

## Best Practices

### Writing Unit Tests

1. **Follow AAA Pattern**: Arrange, Act, Assert
2. **One assertion per test** (when possible)
3. **Use descriptive test names**: `Method_Scenario_ExpectedResult`
4. **Test edge cases**: null, empty, boundary values
5. **Use test data builders**: Use Bogus for realistic data

**Example**:
```csharp
[Theory]
[InlineData("")]
[InlineData("   ")]
[InlineData(null)]
public void Create_WithInvalidEmail_ShouldThrowArgumentException(string invalidEmail)
{
    // Arrange & Act
    Action act = () => Email.Create(invalidEmail);

    // Assert
    act.Should().Throw<ArgumentException>();
}
```

### Writing Integration Tests

1. **Use Testcontainers** for real dependencies
2. **Clean up after tests**: Use fixtures with proper disposal
3. **Test realistic scenarios**: Simulate actual user behavior
4. **Verify side effects**: Check database, events, logs
5. **Use realistic test data**: Real GTFS files, valid coordinates

### Writing E2E Tests

1. **Test critical user journeys**: Happy path first
2. **Test error scenarios**: Network failures, API errors
3. **Use stable selectors**: Data attributes, not CSS classes
4. **Take screenshots on failure**: Automatic with Playwright
5. **Run in parallel**: Use Playwright's built-in parallelization

### Writing Performance Tests

1. **Set baseline**: Establish performance baseline early
2. **Test at scale**: Use realistic data volumes
3. **Monitor memory**: Check for memory leaks
4. **Compare results**: Track performance over time
5. **Set thresholds**: Fail on significant regressions

## Troubleshooting

### Tests Failing Locally

**Issue**: Tests pass in CI but fail locally

**Solution**:
```bash
# Clean build artifacts
dotnet clean
rm -rf */bin */obj

# Restore dependencies
dotnet restore

# Rebuild
dotnet build

# Run tests
dotnet test
```

### Testcontainers Issues

**Issue**: Containers fail to start

**Solution**:
```bash
# Check Docker is running
docker ps

# Pull required images
docker pull postgres:16-alpine
docker pull redis:7-alpine
docker pull rabbitmq:3-management-alpine

# Clean up old containers
docker system prune -a
```

### Coverage Not Generated

**Issue**: Coverage reports are empty

**Solution**:
```bash
# Ensure coverlet is installed
dotnet add package coverlet.collector

# Use explicit settings file
dotnet test --settings coverlet.runsettings --collect:"XPlat Code Coverage"
```

### E2E Tests Timeout

**Issue**: E2E tests timeout waiting for application

**Solution**:
```bash
# Increase timeout in playwright.config.ts
timeout: 60000  // 60 seconds

# Check application logs
docker-compose logs

# Verify health endpoint
curl http://localhost:3000/health
```

### Load Tests High Error Rate

**Issue**: Load tests show high error rate

**Solution**:
1. Check application logs for errors
2. Verify database connection pool size
3. Check resource limits (CPU, memory)
4. Reduce load gradually to find breaking point
5. Add monitoring (Prometheus, Grafana)

## Additional Resources

- [xUnit Documentation](https://xunit.net/)
- [Testcontainers Documentation](https://dotnet.testcontainers.org/)
- [Playwright Documentation](https://playwright.dev/)
- [k6 Documentation](https://k6.io/docs/)
- [BenchmarkDotNet Documentation](https://benchmarkdotnet.org/)

## Support

For issues or questions:
1. Check this documentation
2. Search existing issues
3. Ask in team chat
4. Create a GitHub issue

---

**Last Updated**: 2024-11-17
**Maintained by**: MaaS Platform Team
