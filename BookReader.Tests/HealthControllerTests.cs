using BookReader.API.Controllers;

[TestFixture]
public class HealthControllerTests
{
    [Test]
    public void Get_ShouldReturnHealthyStatus()
    {
        var result = new HealthController().Get();

        Assert.That(result, Is.Not.Null);
        Assert.That(result.GetType().GetProperty("status")!.GetValue(result), Is.EqualTo("Healthy"));
    }
}
