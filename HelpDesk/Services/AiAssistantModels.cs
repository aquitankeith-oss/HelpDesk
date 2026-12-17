namespace HelpDesk.Services;

public sealed class AiCategoryOption
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public sealed class AiPriorityOption
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public sealed class AiClassificationResult
{
    public string CategoryName { get; set; } = string.Empty;
    public string PriorityName { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public string[] Keywords { get; set; } = Array.Empty<string>();
}

public sealed class AiTroubleshootingResult
{
    public string[] PossibleCauses { get; set; } = Array.Empty<string>();
    public string[] RecommendedSteps { get; set; } = Array.Empty<string>();
    public string[] VerificationChecks { get; set; } = Array.Empty<string>();
    public string[] Precautions { get; set; } = Array.Empty<string>();
    public string[] InformationToProvide { get; set; } = Array.Empty<string>();
    public string[] EscalationGuidance { get; set; } = Array.Empty<string>();
}

public sealed class AiDescriptionResult
{
    public string ImprovedDescription { get; set; } = string.Empty;
    public string[] MissingDetails { get; set; } = Array.Empty<string>();
}

public sealed class AiTicketInput
{
    [System.ComponentModel.DataAnnotations.Required]
    [System.ComponentModel.DataAnnotations.StringLength(150, MinimumLength = 5)]
    public string Title { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.Required]
    [System.ComponentModel.DataAnnotations.StringLength(4000, MinimumLength = 10)]
    public string Description { get; set; } = string.Empty;

    public int? CategoryId { get; set; }
}
