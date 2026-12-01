namespace CampusPulse.Api.Tests;

public sealed class PostgreSqlFactAttribute : FactAttribute
{
    public PostgreSqlFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(
            Environment.GetEnvironmentVariable("CAMPUSPULSE_TEST_POSTGRES_CONNECTION_STRING")))
        {
            Skip = "Requires CAMPUSPULSE_TEST_POSTGRES_CONNECTION_STRING.";
        }
    }
}
