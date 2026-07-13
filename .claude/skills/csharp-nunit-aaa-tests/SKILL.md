---
name: csharp-nunit-aaa-tests
description: Generate C# NUnit tests following the AAA (Arrange, Act, Assert) pattern with consistent naming conventions. Use this skill whenever the user asks to create or generate unit tests in C#, write NUnit tests, add test coverage, or generate test methods. Applies to any C# test generation task regardless of project type, method complexity, or test style (sync, async, or parameterized). Always use this skill for C#/NUnit test generation.
---

# C# NUnit AAA Test Generator

Generate professional, well-structured NUnit tests using the Arrange-Act-Assert pattern with consistent naming and formatting.

## Naming Conventions

### Test Class Naming
```
[ClassName]Tests
```
- Suffix the class name under test with `Tests`
- Example: If testing `UserService`, create `UserServiceTests`

### Test Method Naming
```
Test[MethodName]_When[Condition]_[Expectation]
```
- **Test[MethodName]** - The method being tested (e.g., `TestCreateUser`, `TestValidateEmail`)
- **When[Condition]** - The specific condition or scenario (e.g., `WhenEmailIsEmpty`, `WhenUserAlreadyExists`)
- **[Expectation]** - The expected outcome (e.g., `ThrowsArgumentException`, `ReturnsTrue`, `UpdatesDatabase`)

**Examples:**
- `TestCreateUser_WhenEmailIsValid_ReturnsNewUser`
- `TestValidateEmail_WhenEmailIsEmpty_ThrowsArgumentException`
- `TestGetUserById_WhenUserNotFound_ReturnsNull`
- `TestProcessOrder_WhenInventoryInsufficient_ThrowsInvalidOperationException`

## AAA Pattern Structure

Every test must follow the Arrange-Act-Assert pattern with clear comment sections:

```csharp
// Arrange
// Set up test data, mock objects, and initialize the system under test

// Act
// Execute the method being tested

// Assert
// Verify the results match expectations
```

## Test Class Template

```csharp
using NUnit.Framework;
using Moq;  // if mocking is needed
using FluentAssertions;  // if using FluentAssertions

namespace YourNamespace.Tests
{
    [TestFixture]
    public class [ClassName]Tests
    {
        private [ClassName] _systemUnderTest;  // SUT
        
        [SetUp]
        public void Setup()
        {
            // Initialize the SUT and any dependencies
            _systemUnderTest = new [ClassName]();
        }
        
        [Test]
        public void Test[MethodName]_When[Condition]_[Expectation]()
        {
            // Arrange
            // Set up test data
            
            // Act
            // Execute the method
            
            // Assert
            // Verify results
        }
    }
}
```

## Test Types and Examples

### 1. Synchronous Test (Basic)

```csharp
[Test]
public void TestAdd_WhenAddingTwoPositiveNumbers_ReturnsCorrectSum()
{
    // Arrange
    var calculator = new Calculator();
    int a = 5;
    int b = 3;
    
    // Act
    int result = calculator.Add(a, b);
    
    // Assert
    Assert.That(result, Is.EqualTo(8));
}
```

### 2. Synchronous Test with FluentAssertions

```csharp
[Test]
public void TestAdd_WhenAddingTwoPositiveNumbers_ReturnsCorrectSum()
{
    // Arrange
    var calculator = new Calculator();
    int a = 5;
    int b = 3;
    
    // Act
    int result = calculator.Add(a, b);
    
    // Assert
    result.Should().Be(8);
}
```

### 3. Async Test Method

```csharp
[Test]
public async Task TestFetchUserAsync_WhenUserExists_ReturnsUser()
{
    // Arrange
    var mockRepository = new Mock<IUserRepository>();
    var userId = 1;
    var expectedUser = new User { Id = userId, Name = "John Doe" };
    mockRepository.Setup(r => r.GetUserByIdAsync(userId))
        .ReturnsAsync(expectedUser);
    var userService = new UserService(mockRepository.Object);
    
    // Act
    var result = await userService.GetUserAsync(userId);
    
    // Assert
    result.Should().BeEquivalentTo(expectedUser);
}
```

### 4. Parameterized Test with [TestCase]

```csharp
[TestCase(2, 2, 4)]
[TestCase(5, 3, 8)]
[TestCase(-1, 1, 0)]
[TestCase(0, 0, 0)]
public void TestAdd_WithVariousInputs_ReturnsCorrectSum(int a, int b, int expected)
{
    // Arrange
    var calculator = new Calculator();
    
    // Act
    int result = calculator.Add(a, b);
    
    // Assert
    result.Should().Be(expected);
}
```

### 5. Test with Exception Expectation

```csharp
[Test]
public void TestCreateUser_WhenEmailIsEmpty_ThrowsArgumentException()
{
    // Arrange
    var userService = new UserService();
    var invalidUser = new User { Name = "John", Email = "" };
    
    // Act & Assert
    Assert.Throws<ArgumentException>(() => userService.CreateUser(invalidUser));
}
```

**Using FluentAssertions:**
```csharp
[Test]
public void TestCreateUser_WhenEmailIsEmpty_ThrowsArgumentException()
{
    // Arrange
    var userService = new UserService();
    var invalidUser = new User { Name = "John", Email = "" };
    
    // Act & Assert
    userService.Invoking(s => s.CreateUser(invalidUser))
        .Should()
        .Throw<ArgumentException>()
        .WithMessage("*Email cannot be empty*");
}
```

## Guidelines

### Arrange Section
- Initialize test data and objects
- Set up mocks with expected behaviors
- Configure the System Under Test (SUT)
- Keep setup focused and minimal

### Act Section
- Call exactly one method on the SUT
- Pass arranged data to the method
- Capture the result or exception
- Keep this section short and clear

### Assert Section
- Verify the expected outcome
- Check return values, state changes, or exceptions
- Use descriptive assertion messages when needed
- Avoid multiple unrelated assertions (one logical assertion per test)

### Best Practices
- One logical assertion per test method
- Use descriptive variable names
- Keep tests independent (no dependencies between tests)
- Use meaningful test data, not random values
- Mock external dependencies to isolate the SUT
- When testing async methods, always use `async Task` and `await`
- Use `[TestCase]` attributes for parameterized tests to avoid code duplication

## Assertion Style

You can use either **NUnit Assertions** or **FluentAssertions** style (user preference):

### NUnit Style
```csharp
Assert.That(result, Is.EqualTo(expected));
Assert.That(value, Is.GreaterThan(0));
Assert.That(list, Is.Empty);
Assert.Throws<Exception>(() => method());
```

### FluentAssertions Style
```csharp
result.Should().Be(expected);
value.Should().BeGreaterThan(0);
list.Should().BeEmpty();
action.Should().Throw<Exception>();
```

Both styles are acceptable. Use the style the project prefers or let the user specify.

## Required Using Statements

Always include necessary using statements at the top of the generated test class:

```csharp
using NUnit.Framework;
using [Namespace];  // For the classes being tested
using FluentAssertions;  // If using FluentAssertions
using Moq;  // If using mocks
```

## Generation Instructions

When generating tests:

1. **Analyze the method signature** - Understand parameters, return type, and potential exceptions
2. **Create appropriate test name** - Follow the `Test[Method]_When[Condition]_[Expectation]` pattern
3. **Structure with AAA pattern** - Use clear comment sections for Arrange, Act, and Assert
4. **Generate complete class** - Include namespace, using statements, [TestFixture] attribute, and proper setup
5. **Use consistent style** - Match the assertion style indicated by the user or use a mix
6. **Handle edge cases** - Create tests for normal cases, edge cases, and error conditions
7. **For async methods** - Use `async Task` return type and `await` in the Act section
8. **For parameterized tests** - Use `[TestCase]` attributes for testing multiple input/output combinations

## Example: Complete Test Class

```csharp
using NUnit.Framework;
using FluentAssertions;
using YourProject.Services;

namespace YourProject.Tests.Services
{
    [TestFixture]
    public class UserServiceTests
    {
        private UserService _userService;

        [SetUp]
        public void Setup()
        {
            _userService = new UserService();
        }

        [Test]
        public void TestGetUserById_WhenUserExists_ReturnsUser()
        {
            // Arrange
            var userId = 1;
            var expectedName = "John Doe";

            // Act
            var result = _userService.GetUserById(userId);

            // Assert
            result.Should().NotBeNull();
            result.Id.Should().Be(userId);
            result.Name.Should().Be(expectedName);
        }

        [Test]
        public void TestGetUserById_WhenUserNotFound_ReturnsNull()
        {
            // Arrange
            var nonExistentUserId = 999;

            // Act
            var result = _userService.GetUserById(nonExistentUserId);

            // Assert
            result.Should().BeNull();
        }

        [TestCase("valid@email.com", true)]
        [TestCase("", false)]
        [TestCase("invalid.email", false)]
        public void TestValidateEmail_WithVariousInputs_ReturnsExpectedResult(string email, bool expected)
        {
            // Arrange
            // (none needed, using test case data)

            // Act
            var result = _userService.ValidateEmail(email);

            // Assert
            result.Should().Be(expected);
        }
    }
}
```
