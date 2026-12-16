namespace HelpDesk.Services;

public interface IAiAssistantService
{
    bool IsAvailable { get; }

    Task<AiClassificationResult?> ClassifyTicketAsync(
        string title,
        string description,
        IReadOnlyList<AiCategoryOption> categories,
        IReadOnlyList<AiPriorityOption> priorities,
        CancellationToken cancellationToken = default);

    Task<AiTroubleshootingResult?> GetTroubleshootingAsync(
        string title,
        string description,
        string category,
        IReadOnlyList<string> previousSteps,
        CancellationToken cancellationToken = default);

    Task<AiDescriptionResult?> ImproveTicketDescriptionAsync(
        string title,
        string description,
        CancellationToken cancellationToken = default);
}
