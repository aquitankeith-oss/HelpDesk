namespace HelpDesk.Tests.E2E.Utils;

public static class TestData
{
    public static string Token(int length = 8) => Guid.NewGuid().ToString("N")[..length];
    public static string UniqueTitle(string prefix) => $"{prefix} {Token()}";
    public static string UniqueEmail(string prefix) => $"{prefix}.{Token()}@helpdesk.local";
}