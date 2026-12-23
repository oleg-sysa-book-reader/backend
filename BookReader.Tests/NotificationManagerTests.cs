using BookReader.NotificationService.Services;
using Microsoft.AspNetCore.Http;
using Moq;

[TestFixture]
public class NotificationManagerTests
{
    [Test]
    public async Task SendAsync_ShouldWriteSerializedMessageToAllConnections()
    {
        var manager = new NotificationManager(Mock.Of<Microsoft.Extensions.Logging.ILogger<NotificationManager>>());
        var first = new DefaultHttpContext();
        first.Response.Body = new MemoryStream();
        var second = new DefaultHttpContext();
        second.Response.Body = new MemoryStream();
        manager.Add(3, first.Response);
        manager.Add(3, second.Response);

        await manager.SendAsync(3, new { Status = "ready" });

        foreach (var response in new[] { first.Response, second.Response })
        {
            response.Body.Position = 0;
            using var reader = new StreamReader(response.Body);
            Assert.That(await reader.ReadToEndAsync(), Is.EqualTo("data: {\"Status\":\"ready\"}\n\n"));
        }
    }

    [Test]
    public void Remove_WhenLastConnectionIsRemoved_ShouldRemoveUserConnections()
    {
        var manager = new NotificationManager(Mock.Of<Microsoft.Extensions.Logging.ILogger<NotificationManager>>());
        var response = new DefaultHttpContext().Response;
        manager.Add(3, response);

        manager.Remove(3, response);

        Assert.That(manager.GetConnections(3), Is.Empty);
    }
}
