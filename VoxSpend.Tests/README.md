# VoxSpend Test Suite

This project contains comprehensive unit and integration tests for the VoxSpend application using NUnit framework.

## Test Structure

```
VoxSpend.Tests/
├── Unit/
│   ├── Services/          # Unit tests for Core services
│   └── Controllers/       # Unit tests for API controllers
├── Integration/           # Integration tests
├── Helpers/              # Test helper classes and utilities
├── TestData/             # Test data files
└── TestSettings/         # Test configuration files
```

## Test Categories

### Unit Tests

#### Services Tests
- **AuthServiceTests**: Authentication, registration, password management, JWT tokens
- **TransactionServiceTests**: CRUD operations, analytics, export functionality
- **CategoryServiceTests**: Category management, validation

#### Controller Tests
- **AuthControllerTests**: API endpoint testing for authentication
- **TransactionsControllerTests**: API endpoint testing for transaction operations

### Integration Tests
- **AuthIntegrationTests**: End-to-end authentication workflows

## Key Testing Features

### Test Data Builder
- **TestDataBuilder**: Generates realistic test data using AutoFixture
- **Customizable**: Easy to customize generated data for specific test scenarios
- **Type-safe**: Strong typing for all generated objects

### Mock Factory
- **MockFactory**: Centralized mock creation for common dependencies
- **Consistent**: Provides consistent mock setups across tests
- **Easy configuration**: Simple methods to create pre-configured mocks

### Test Base Classes
- **TestBase**: Common test setup and utilities
- **AutoMapper**: Pre-configured mapping profiles
- **In-Memory Database**: Database context for integration tests

## Running Tests

### Command Line

```bash
# Run all tests
dotnet test

# Run specific test category
dotnet test --filter "Category=Unit"
dotnet test --filter "Category=Integration"

# Run tests with coverage
dotnet test --collect:"XPlat Code Coverage"

# Run tests with custom settings
dotnet test --settings VoxSpend.Tests/TestSettings/NUnit.runsettings

# Run specific test class
dotnet test --filter "ClassName=AuthServiceTests"

# Run specific test method
dotnet test --filter "Name=AuthenticateAsync_WithValidCredentials_ReturnsAuthResponse"
```

### Visual Studio
1. Open Test Explorer (Test → Test Explorer)
2. Build the solution
3. Tests will appear automatically in Test Explorer
4. Right-click to run individual tests or test groups

## Test Patterns Used

### AAA Pattern
All tests follow the **Arrange-Act-Assert** pattern:
- **Arrange**: Set up test data and mocks
- **Act**: Execute the method under test
- **Assert**: Verify the expected behavior

### FluentAssertions
Tests use FluentAssertions for readable and expressive assertions:
```csharp
result.Should().NotBeNull();
result.Success.Should().BeTrue();
result.Data.Should().HaveCount(5);
```

### Moq Framework
Dependencies are mocked using Moq:
```csharp
_mockService.Setup(x => x.Method(It.IsAny<string>()))
           .ReturnsAsync(expectedResult);
```

## Coverage Goals

- **Services**: 90%+ coverage for business logic
- **Controllers**: 85%+ coverage for API endpoints
- **Integration**: Key user workflows covered

## Best Practices

1. **Test Isolation**: Each test is independent and can run in any order
2. **Descriptive Names**: Test names clearly describe the scenario and expected outcome
3. **Single Responsibility**: Each test verifies one specific behavior
4. **Realistic Data**: Test data resembles production data
5. **Fast Execution**: Unit tests execute quickly; integration tests are kept minimal

## Adding New Tests

### For New Services
1. Create test class in `Unit/Services/`
2. Inherit from `TestBase`
3. Use `MockFactory` for dependencies
4. Follow existing naming patterns

### For New Controllers
1. Create test class in `Unit/Controllers/`
2. Mock the HTTP context for authenticated endpoints
3. Test all HTTP status codes
4. Verify API response formats

### For Integration Tests
1. Create test class in `Integration/`
2. Use `WebApplicationFactory` for full application testing
3. Use in-memory database for data persistence
4. Test complete user workflows

## Debugging Tests

- Set breakpoints in test methods
- Use Test Explorer to debug individual tests
- Check test output for detailed failure information
- Use `Assert.That()` with custom messages for better debugging

## Dependencies

- **NUnit**: Testing framework
- **FluentAssertions**: Fluent assertion library
- **Moq**: Mocking framework
- **AutoFixture**: Test data generation
- **Microsoft.AspNetCore.Mvc.Testing**: Integration testing
- **Microsoft.EntityFrameworkCore.InMemory**: In-memory database for testing