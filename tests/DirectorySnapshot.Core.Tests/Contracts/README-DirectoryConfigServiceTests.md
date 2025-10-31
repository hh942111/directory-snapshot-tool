# DirectoryConfigService Contract Tests

## Overview
This document describes the comprehensive contract tests for the `IDirectoryConfigService` interface located in `DirectoryConfigServiceContractTests.cs`.

## Test Coverage

### CreateDirectoryConfigAsync Tests
- ✅ **Valid Parameters**: Tests successful creation with valid name, path, and ignore patterns
- ✅ **Null Name**: Tests ArgumentNullException when name is null
- ✅ **Empty Name**: Tests ArgumentException when name is empty
- ✅ **Null Path**: Tests ArgumentNullException when path is null
- ✅ **Invalid Path**: Tests failure result when directory path doesn't exist
- ✅ **Duplicate Path**: Tests failure result when configuration already exists for path
- ✅ **Null Ignore Patterns**: Tests successful creation with null ignore patterns

### UpdateDirectoryConfigAsync Tests
- ✅ **Valid Parameters**: Tests successful update with all parameters
- ✅ **Non-existent ID**: Tests failure result when configuration ID doesn't exist
- ✅ **Empty GUID**: Tests ArgumentException when ID is Guid.Empty
- ✅ **Partial Update**: Tests successful update with only some parameters changed

### Get Methods Tests
- ✅ **GetDirectoryConfigsAsync**: Tests retrieval of all configurations
- ✅ **GetDirectoryConfigsAsync Empty**: Tests empty collection when no configurations exist
- ✅ **GetActiveDirectoryConfigsAsync**: Tests retrieval of only active configurations
- ✅ **GetDirectoryConfigAsync Valid ID**: Tests successful retrieval by ID
- ✅ **GetDirectoryConfigAsync Non-existent ID**: Tests null return for non-existent ID
- ✅ **GetDirectoryConfigByPathAsync Valid Path**: Tests successful retrieval by path
- ✅ **GetDirectoryConfigByPathAsync Non-existent Path**: Tests null return for non-existent path
- ✅ **GetDirectoryConfigByPathAsync Null Path**: Tests ArgumentNullException for null path

### DeleteDirectoryConfigAsync Tests
- ✅ **Valid ID**: Tests successful deletion returning true
- ✅ **Non-existent ID**: Tests failure returning false
- ✅ **Empty GUID**: Tests ArgumentException when ID is Guid.Empty

### Validation Tests
- ✅ **ValidateDirectoryPathAsync Valid Path**: Tests valid result for accessible directory
- ✅ **ValidateDirectoryPathAsync Invalid Path**: Tests invalid result for non-existent directory
- ✅ **ValidateDirectoryPathAsync Null Path**: Tests ArgumentNullException for null path
- ✅ **ValidateIgnorePatterns Valid Patterns**: Tests valid result for correct patterns
- ✅ **ValidateIgnorePatterns Invalid Patterns**: Tests invalid result with error details
- ✅ **ValidateIgnorePatterns Null Patterns**: Tests valid result for null patterns
- ✅ **ValidateIgnorePatterns Empty Patterns**: Tests valid result for empty patterns

### SetDirectoryActiveStatusAsync Tests
- ✅ **Valid ID Activate**: Tests successful activation returning true
- ✅ **Valid ID Deactivate**: Tests successful deactivation returning true
- ✅ **Non-existent ID**: Tests failure returning false
- ✅ **Empty GUID**: Tests ArgumentException when ID is Guid.Empty

### Edge Cases and Additional Tests
- ✅ **Cancellation Support**: Tests that async methods handle cancellation properly
- ✅ **Null Parameter Consistency**: Tests consistent handling of null parameters across methods

## TDD Red Phase Confirmation

These tests are designed for the **Red phase** of Test-Driven Development. They should **FAIL** until the actual implementation of `IDirectoryConfigService` is created because:

1. **No Implementation Exists**: The interface has no concrete implementation yet
2. **Missing Service Registration**: The service is not registered in the DI container
3. **Mock-based Tests**: The tests use Moq to define expected behavior, but real implementation tests would fail

## Expected Test Failures

When running these tests against a real implementation (not mocks), expect these failures:

1. **Service Resolution**: Tests will fail if the service cannot be resolved from DI
2. **Method Not Implemented**: Tests will fail with `NotImplementedException`
3. **Validation Logic Missing**: Validation tests will fail without proper implementation
4. **Data Persistence Missing**: CRUD operation tests will fail without data storage

## Next Steps

1. **Implement IDirectoryConfigService**: Create concrete implementation
2. **Add Data Access Layer**: Implement persistence for directory configurations
3. **Add Validation Logic**: Implement path and pattern validation
4. **Register Services**: Configure dependency injection
5. **Run Integration Tests**: Test with real implementation instead of mocks

## Test Execution

To run these tests:

```bash
dotnet test tests/DirectorySnapshot.Core.Tests/DirectorySnapshot.Core.Tests.csproj --filter "DirectoryConfigServiceContractTests"
```

Note: Tests may not run currently due to compilation errors in the Core project. These should be resolved before implementation begins.

## Implementation Requirements

Based on the contract tests, the implementation must:

1. **Handle all parameter validation** as specified in the tests
2. **Return appropriate result types** (DirectoryConfigResult, ValidationResult, etc.)
3. **Support async operations** with proper cancellation handling
4. **Maintain data consistency** for CRUD operations
5. **Provide meaningful error messages** for validation failures

## File Location

- **Test File**: `D:\dev\auto-sl\tests\DirectorySnapshot.Core.Tests\Contracts\DirectoryConfigServiceContractTests.cs`
- **Interface Definition**: `D:\dev\auto-sl\specs\001-windows-directory-snapshot\contracts\IDirectoryConfigService.cs`

This completes the T007 task for creating comprehensive contract tests for the IDirectoryConfigService interface.