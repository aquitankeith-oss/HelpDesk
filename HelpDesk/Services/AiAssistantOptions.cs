namespace HelpDesk.Services;

public class AiAssistantOptions
{
    public bool Enabled { get; set; }
    public string ApiKey { get; set; } = string.Empty;
    public string Model { get; set; } = "gpt-5.4-mini";
    public int TimeoutSeconds { get; set; } = 20;
}