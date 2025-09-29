# Demo.DbSyntaxTests

A demonstration project showcasing automatic SQL syntax testing and dependency injection registration validation for all repository classes in a project.

## Project Structure

- **Demo.DAL** - Main Web API project containing:
  - Repository interfaces (`IDbRepository`, `IUserRepository`, `IOrderRepository`)
  - Real repository implementations with SQL queries using Dapper
  - Data models (`UserModel`, `OrderModel`)
  - Infrastructure stubs and database connection management

- **Demo.Migrator** - Database migration project:
  - `MigratorRunner` - migration execution engine
  - `VersionTable` - version table configuration
  - Sample migrations for table creation

- **Demo.Tests** - Test project:
  - `DbSyntaxTests` - automatic SQL syntax tests
  - `DefaultValuesUtil` - test data generation utilities

## Core Concept

The main idea behind `DbSyntaxTests` is to run SQL scripts and validate syntax without focusing on secondary concerns like indexes or integrity constraints. **We only need to verify that scripts don't fail at the SQL syntax analysis level.**

To achieve comprehensive coverage, we run all repository methods in **two variations**:
1. **Empty values** - testing with empty strings, null arrays, and default parameter values
2. **Non-empty values** - testing with populated models and filters

This approach helps catch most edge cases of dynamic SQL construction that depends on input data conditions.

### What the Tests Do

`DbSyntaxTests` automatically:

1. **Discovers all repositories** - scans assemblies to find all classes implementing `IDbRepository`
2. **Registers them in DI** - automatically configures Dependency Injection
3. **Creates test cases** - for each method of each repository
4. **Tests with different data**:
   - Empty parameter values (empty strings, null arrays, default instances)
   - Populated parameter values (generated test data)
5. **Catches errors**:
   - SQL syntax errors (PostgresException with state code 42601)
   - Npgsql data type issues
   - Dependency injection registration problems

## Benefits

✅ **Automatic coverage** - no need to write individual tests for each repository  
✅ **Early error detection** - SQL errors are caught during testing phase  
✅ **DI validation** - ensures proper dependency configuration  
✅ **Scalability** - automatically includes new repositories  
✅ **Clean architecture** - no dependencies on specific platform libraries  
✅ **Syntax focus** - validates core SQL correctness without database constraints

## Usage

1. Configure PostgreSQL connection string in `appsettings.Development.json`
2. Run tests: `dotnet test`

## Running Without Database

The project works even without a real database - tests verify:
- Repository registration in DI container
- Successful instance creation
- No exceptions when calling methods with stubs

For full SQL syntax validation, PostgreSQL setup is required.

## Adapting for Other Projects

1. Copy `DbSyntaxTests.cs` and `DefaultValuesUtil.cs` to your test project
2. Update namespaces and assembly references
3. Add required NuGet packages
4. Configure database connection string
5. Adapt error handling logic if needed

## Key Testing Strategy

The dual-variation approach (empty vs non-empty parameters) is crucial because:

- **Empty values** test default SQL paths and null handling
- **Non-empty values** test conditional SQL generation and parameter binding
- Together they cover most dynamic SQL construction scenarios
- Catches syntax errors in both simple and complex query variations

This strategy ensures that SQL scripts are syntactically correct regardless of input data variations, providing confidence in repository implementations without requiring complex integration test setups.

## Extensions

This pattern can be extended for:
- Query performance testing
- SQL injection security validation
- Database schema validation
- Automatic API documentation generation