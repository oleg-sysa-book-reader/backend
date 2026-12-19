using System.IdentityModel.Tokens.Jwt;
using BookReader.Core.Abstract.Repositories;
using BookReader.Core.Business;
using BookReader.Core.Models.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;

[TestFixture]
public class AuthServiceTests
{
    private Mock<IUserRepository> _repository = null!;
    private Mock<IPasswordHasher<User>> _passwordHasher = null!;
    private AuthService _service = null!;

    [SetUp]
    public void Setup()
    {
        _repository = new Mock<IUserRepository>();
        _passwordHasher = new Mock<IPasswordHasher<User>>();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = "unit-test-secret-key-with-at-least-32-characters",
                ["Jwt:Issuer"] = "BookReader.Tests",
                ["Jwt:Audience"] = "BookReader.Tests",
                ["Jwt:ExpiresMinutes"] = "60"
            })
            .Build();

        _service = new AuthService(
            _repository.Object,
            _passwordHasher.Object,
            configuration,
            Mock.Of<ILogger<AuthService>>(),
            Mock.Of<IHttpContextAccessor>());
    }

    [TestCase(" ", "en", "de")]
    [TestCase("Test User", "EN", "de")]
    [TestCase("Test User", "en", "en")]
    [TestCase("Test User", "en", "ger")]
    public async Task RegisterAsync_WhenProfileIsInvalid_ShouldReturnFailure(
        string name,
        string primaryLanguage,
        string learningLanguage)
    {
        var result = await _service.RegisterAsync(
            "test@example.com",
            "password",
            name,
            primaryLanguage,
            learningLanguage,
            CancellationToken.None);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo("Invalid registration profile"));
        _repository.Verify(
            r => r.GetAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task RegisterAsync_WhenUserAlreadyExists_ShouldReturnFailure()
    {
        _repository
            .Setup(r => r.GetAsync("test@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateUser());

        var result = await _service.RegisterAsync(
            "test@example.com",
            "password",
            "Test User",
            "en",
            "de",
            CancellationToken.None);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo("User already exists"));
        _passwordHasher.Verify(
            h => h.HashPassword(It.IsAny<User>(), It.IsAny<string>()),
            Times.Never);
    }

    [Test]
    public async Task RegisterAsync_WhenRegistrationSucceeds_ShouldHashPasswordAddUserAndReturnToken()
    {
        var savedUser = CreateUser();
        _repository
            .SetupSequence(r => r.GetAsync("test@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null)
            .ReturnsAsync(savedUser);
        _passwordHasher
            .Setup(h => h.HashPassword(It.IsAny<User>(), "password"))
            .Returns("hashed-password");

        var result = await _service.RegisterAsync(
            "test@example.com",
            "password",
            "  Test User  ",
            "en",
            "de",
            CancellationToken.None);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Data, Is.Not.Null.And.Not.Empty);
        _repository.Verify(
            r => r.AddAsync(
                It.Is<User>(u =>
                    u.Name == "Test User" &&
                    u.PasswordHash == "hashed-password" &&
                    u.Preferences != null &&
                    u.Preferences.PrimaryLanguage == "en" &&
                    u.Preferences.LearningLanguage == "de")),
            Times.Once);
        Assert.That(new JwtSecurityTokenHandler().ReadJwtToken(result.Data!).Issuer, Is.EqualTo("BookReader.Tests"));
    }

    [Test]
    public async Task LoginAsync_WhenCredentialsAreInvalid_ShouldReturnFailure()
    {
        var user = CreateUser();
        user.PasswordHash = "hashed-password";
        _repository
            .Setup(r => r.GetAsync(user.Email, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _passwordHasher
            .Setup(h => h.VerifyHashedPassword(user, "hashed-password", "wrong-password"))
            .Returns(PasswordVerificationResult.Failed);

        var result = await _service.LoginAsync(
            user.Email,
            "wrong-password",
            CancellationToken.None);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo("Invalid credentials"));
    }

    [Test]
    public async Task LoginAsync_WhenCredentialsAreValid_ShouldReturnToken()
    {
        var user = CreateUser();
        user.PasswordHash = "hashed-password";
        _repository
            .Setup(r => r.GetAsync(user.Email, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _passwordHasher
            .Setup(h => h.VerifyHashedPassword(user, "hashed-password", "password"))
            .Returns(PasswordVerificationResult.Success);

        var result = await _service.LoginAsync(
            user.Email,
            "password",
            CancellationToken.None);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Data, Is.Not.Null.And.Not.Empty);
    }

    [Test]
    public async Task RegisterExternalAsync_WhenNewUser_ShouldAddUserAndReturnToken()
    {
        var savedUser = CreateUser();
        savedUser.ExternalId = "external-id";
        _repository
            .SetupSequence(r => r.GetAsync(savedUser.Email, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null)
            .ReturnsAsync(savedUser);

        var result = await _service.RegisterExternalAsync(
            savedUser.Email,
            "external-id",
            "  Test User  ",
            "en",
            "de",
            CancellationToken.None);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Data, Is.Not.Null.And.Not.Empty);
        _repository.Verify(
            r => r.AddAsync(
                It.Is<User>(u =>
                    u.Name == "Test User" &&
                    u.ExternalId == "external-id" &&
                    u.Preferences != null)),
            Times.Once);
    }

    [Test]
    public async Task LoginExternalAsync_WhenExternalIdDoesNotMatch_ShouldReturnFailure()
    {
        var user = CreateUser();
        user.ExternalId = "another-id";
        _repository
            .Setup(r => r.GetByExternalIdAsync("external-id", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        var result = await _service.LoginExternalAsync(
            user.Email,
            "external-id",
            CancellationToken.None);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo("Invalid credentials"));
    }

    [Test]
    public void GenerateToken_WhenPreferencesAreMissing_ShouldThrow()
    {
        var user = CreateUser();
        user.Preferences = null;

        Assert.That(
            () => _service.GenerateToken(user),
            Throws.InvalidOperationException.With.Message.EqualTo("User preferences are missing"));
    }

    private static User CreateUser()
    {
        return new User
        {
            Id = 1,
            Email = "test@example.com",
            Name = "Test User",
            RoleId = 1,
            Role = new Role { Id = 1, Name = "User" },
            Preferences = new UserPreferences
            {
                PrimaryLanguage = "en",
                LearningLanguage = "de"
            }
        };
    }
}
