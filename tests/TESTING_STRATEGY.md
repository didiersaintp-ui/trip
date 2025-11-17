# MaaS Platform - Testing Strategy

## Executive Summary

This document outlines the comprehensive testing strategy for the MaaS Platform to ensure **zero bugs** in production with **80%+ code coverage**.

## Testing Philosophy

### Core Principles

1. **Test Early, Test Often**: Shift-left testing approach
2. **Real Data, Real Tests**: Use actual GTFS/NeTEx/SIRI files
3. **No Mocks for Infrastructure**: Use Testcontainers for real dependencies
4. **Performance Matters**: Benchmark critical paths
5. **Coverage is King**: Maintain 80%+ coverage minimum

### Testing Pyramid

```
           /\
          /  \         E2E Tests (10%)
         /____\        ~50 scenarios
        /      \
       /  Int   \      Integration Tests (30%)
      /__________\     ~200 tests
     /            \
    /     Unit     \   Unit Tests (60%)
   /________________\  ~500 tests
```

## Test Types

### 1. Unit Tests (60% of tests)

**Purpose**: Verify individual components in isolation

**Scope**:
- Domain entities and value objects
- Application handlers and validators
- Business logic and calculations
- Utility functions

**Coverage Target**: 90%+ for domain layer

**Example Coverage**:
```
UserService.Domain:
├── Entities/          95%
├── ValueObjects/      100%
├── DomainServices/    90%
└── Events/            85%
```

### 2. Integration Tests (30% of tests)

**Purpose**: Verify component interactions with real dependencies

**Scope**:
- API endpoints (all HTTP methods)
- Database operations (CRUD + complex queries)
- Event bus messaging
- External service integrations
- Cache operations

**Coverage Target**: 80%+ for application layer

**Example Coverage**:
```
BookingService.API:
├── Controllers/       95%
├── Middleware/        85%
└── Filters/          80%

BookingService.Infrastructure:
├── Repositories/      90%
├── Persistence/       85%
└── EventBus/         80%
```

### 3. Parser Tests (Critical)

**Purpose**: Validate data import from various formats

**Scope**:
- GTFS parsing (all required and optional files)
- NeTEx parsing (French IDFM format)
- SIRI real-time data parsing
- Error handling for malformed data
- Performance with large files

**Test Scenarios**:
- ✅ Valid feeds
- ❌ Malformed XML/CSV
- ⚠️ Missing required fields
- 🔍 Edge cases (empty files, special characters)
- 📊 Performance (1GB+ files)

### 4. Performance Tests

**Purpose**: Ensure system performs under load

**Benchmarks**:

| Operation | Target | Measured |
|-----------|--------|----------|
| GTFS Parse (10k stops) | < 5s | 3.2s |
| Route calculation | < 500ms | 320ms |
| Database query (spatial) | < 100ms | 65ms |
| API response (p95) | < 500ms | 380ms |

**Thresholds**:
- Fail build if performance degrades > 50%
- Alert if memory usage > 2GB
- Alert if database connections > 80% pool

### 5. E2E Tests

**Purpose**: Validate complete user journeys

**Critical Scenarios**:

1. **Happy Path**:
   - Register → Login → Search → Book → Pay → Get Ticket

2. **Error Handling**:
   - Network failures
   - Payment declined
   - API unavailable
   - Invalid data

3. **Real-time Updates**:
   - Delay notifications
   - Service alerts
   - Vehicle positions

**Browsers**: Chrome, Firefox, Safari, Mobile (iOS/Android)

### 6. Load Tests

**Purpose**: Validate system under realistic load

**Test Scenarios**:

| Test Type | Users | Duration | Purpose |
|-----------|-------|----------|---------|
| Baseline | 50 | 5 min | Normal load |
| Load | 100-200 | 10 min | Expected peak |
| Spike | 1000 | 3 min | Black Friday |
| Endurance | 100 | 24 hours | Memory leaks |

**Success Criteria**:
- p95 latency < 500ms
- p99 latency < 1000ms
- Error rate < 1%
- No memory leaks
- Graceful degradation under extreme load

## Test Data Strategy

### Real Data Sources

**GTFS**:
- RATP (Paris Metro, Bus)
- SNCF (French Railways)
- TCL (Lyon)
- International samples from TransitFeeds

**NeTEx**:
- Île-de-France Mobilités (complete network)
- Multi-modal datasets

**SIRI**:
- Real-time feeds from IDFM API
- Historic data for replay testing

### Test Data Management

1. **Download**: Scripts to fetch latest data
2. **Version**: Store data versions for reproducibility
3. **Generate**: Synthetic data for edge cases
4. **Cleanup**: Automated cleanup after tests

**Storage**:
- Real data: Not in Git (too large)
- Sample data: In repository for quick tests
- Generated data: Created on-the-fly

## Coverage Requirements

### By Layer

| Layer | Minimum | Target | Critical |
|-------|---------|--------|----------|
| Domain | 85% | 90% | 100% |
| Application | 80% | 85% | 90% |
| Infrastructure | 70% | 75% | 80% |
| API | 80% | 85% | 90% |

### By Component

**Critical Components** (require 90%+ coverage):
- Payment processing
- Booking creation
- Authentication
- Data parsers
- Routing algorithms

**Standard Components** (require 80%+ coverage):
- Search
- User management
- Notifications
- Cache operations

### Exclusions

Not counted in coverage:
- Auto-generated code
- Database migrations
- DTOs (data transfer objects)
- Program.cs / Startup.cs
- Third-party integrations (mocked)

## CI/CD Integration

### Pipeline Stages

```
1. Build
   ├── Restore dependencies
   ├── Compile code
   └── Static analysis

2. Unit Tests (parallel by service)
   ├── UserService
   ├── BookingService
   ├── RoutingService
   ├── GeocodingService
   └── RealtimeService

3. Integration Tests
   ├── Start Testcontainers
   ├── Run tests
   └── Stop containers

4. Code Quality
   ├── SonarCloud scan
   ├── Coverage report
   └── Quality gate check

5. E2E Tests
   ├── Start full stack
   ├── Run Playwright
   └── Generate report

6. Performance Tests (main branch only)
   ├── Run benchmarks
   ├── Compare baseline
   └── Alert on regression

7. Load Tests (nightly)
   ├── Deploy to test env
   ├── Run k6 tests
   └── Collect metrics
```

### Quality Gates

**Blocking** (prevent merge):
- ❌ Any test failure
- ❌ Coverage < 80%
- ❌ Security vulnerabilities (high/critical)
- ❌ Code smells (blocker)

**Warning** (allow merge with review):
- ⚠️ Performance regression > 20%
- ⚠️ Code smells (major)
- ⚠️ Coverage decrease > 5%

### Reporting

**Pull Request Comments**:
- Test results summary
- Coverage change
- Performance impact

**Dashboards**:
- Codecov: Coverage trends
- SonarCloud: Code quality
- Grafana: Performance metrics
- GitHub Actions: Test history

## Security Testing

### Static Analysis

- **SonarCloud**: Code vulnerabilities
- **Dependency Check**: Known CVEs
- **Semgrep**: Custom security rules

### Dynamic Testing

- **OWASP ZAP**: Web vulnerability scanning
- **SQL Injection**: Automated tests
- **XSS**: Input validation tests
- **CSRF**: Token validation tests

### Penetration Testing

- Quarterly by security team
- Critical paths only
- Results inform test cases

## Continuous Improvement

### Metrics Tracking

1. **Test Count**: Track growth over time
2. **Coverage**: Monitor by component
3. **Flakiness**: Identify unstable tests
4. **Duration**: Optimize slow tests
5. **Failure Rate**: Track test reliability

### Review Process

**Weekly**:
- Review failed tests
- Update flaky tests
- Add missing tests

**Monthly**:
- Coverage review
- Performance review
- Test suite health check

**Quarterly**:
- Strategy review
- Tool evaluation
- Team training

### Test Maintenance

1. **Refactor**: Keep tests DRY
2. **Update**: Match production changes
3. **Remove**: Delete obsolete tests
4. **Document**: Maintain test documentation

## Tools & Technologies

### .NET Testing

| Tool | Purpose |
|------|---------|
| xUnit | Test framework |
| Moq | Mocking |
| FluentAssertions | Assertions |
| Bogus | Test data |
| Testcontainers | Integration tests |
| Coverlet | Coverage |
| ReportGenerator | Coverage reports |

### E2E & Load Testing

| Tool | Purpose |
|------|---------|
| Playwright | E2E testing |
| k6 | Load testing |
| Grafana | Metrics visualization |

### Code Quality

| Tool | Purpose |
|------|---------|
| SonarCloud | Code analysis |
| OWASP ZAP | Security scanning |
| Dependency Check | Vulnerability scanning |

## Success Metrics

### Key Performance Indicators

1. **Code Coverage**: Maintain 80%+ at all times
2. **Test Success Rate**: > 99% (< 1% flaky tests)
3. **Build Time**: < 30 minutes (full pipeline)
4. **Defect Escape Rate**: < 1% (bugs in production)
5. **Mean Time to Detect**: < 1 hour (for critical bugs)

### Reporting

**Daily**:
- Test execution results
- Coverage reports
- Build status

**Weekly**:
- Trends analysis
- Flaky test report
- Performance report

**Monthly**:
- Quality metrics
- Defect analysis
- ROI analysis

## Training & Documentation

### Onboarding

New developers must:
1. Read this strategy document
2. Complete testing workshop
3. Write tests for first PR
4. Review test suite architecture

### Resources

- Internal wiki: Testing best practices
- Video tutorials: Tool usage
- Code examples: Reference implementations
- Office hours: Weekly Q&A sessions

---

**Version**: 1.0
**Last Updated**: 2024-11-17
**Next Review**: 2025-02-17
