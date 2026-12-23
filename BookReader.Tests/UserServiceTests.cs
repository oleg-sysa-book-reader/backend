using BookReader.Core.Abstract.Repositories;
using BookReader.Core.Business;
using BookReader.Core.Models.Entities;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Moq;

[TestFixture]
public class UserServiceTests
{
    [Test]
    public async Task GetUserInfo_WhenUserDoesNotExist_ShouldReturnFailure()
    {
        var repository = new Mock<IUserRepository>();
        repository
            .Setup(r => r.GetFullModelByIdAsync(7, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);
        var service = CreateService(repository);

        var result = await service.GetUserInfo(CancellationToken.None);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo("Can not find data by current user"));
    }

    [Test]
    public async Task GetUserInfo_WhenUserHasPreferences_ShouldReturnMappedInfo()
    {
        var repository = new Mock<IUserRepository>();
        repository
            .Setup(r => r.GetFullModelByIdAsync(7, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new User
            {
                Id = 7,
                Email = "reader@example.com",
                Name = "Reader",
                Preferences = new UserPreferences
                {
                    PrimaryLanguage = "en",
                    LearningLanguage = "de"
                }
            });
        var service = CreateService(repository);

        var result = await service.GetUserInfo(CancellationToken.None);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Data, Is.Not.Null);
        Assert.That(result.Data!.Name, Is.EqualTo("Reader"));
        Assert.That(result.Data.Email, Is.EqualTo("reader@example.com"));
        Assert.That(result.Data.SourceLanguage, Is.EqualTo("en"));
        Assert.That(result.Data.TargetLanguage, Is.EqualTo("de"));
    }

    private static UserService CreateService(Mock<IUserRepository> repository)
    {
        var httpContextAccessor = new Mock<IHttpContextAccessor>();
        httpContextAccessor.SetupGet(a => a.HttpContext).Returns(new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, "7")], "Test"))
        });

        return new UserService(
            repository.Object,
            new ConfigurationBuilder().Build(),
            Mock.Of<Microsoft.Extensions.Logging.ILogger<UserService>>(),
            httpContextAccessor.Object);
    }
}
