namespace HelpDesk.Services;

/// <summary>Outcome of a service operation, with an optional error message and new ID.</summary>
public record ServiceResult(bool Succeeded, string? Error = null, int? Id = null)
{
    public static ServiceResult Ok(int? id = null) => new(true, null, id);
    public static ServiceResult Fail(string error) => new(false, error);
}