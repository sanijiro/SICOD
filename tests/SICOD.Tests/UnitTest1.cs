namespace SICOD.Tests;

public class UnitTest1
{
    [Fact]
    public void SharedProjectIsAvailable()
    {
        Assert.Equal("SICOD", SICOD.Shared.Constants.ApplicationConstants.ApplicationName);
    }
}
