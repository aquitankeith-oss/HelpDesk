using System.Text.Json;
using HelpDesk.Models;
using HelpDesk.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace HelpDesk.Controllers;

[Authorize(Roles = RoleNames.Employee + "," + RoleNames.Technician + "," + RoleNames.Administrator)]
public class AiChatController : Controller
{
    private readonly IAiAssistantService _ai;

    public AiChatController(IAiAssistantService ai)
    {
        _ai = ai;
    }

    [HttpGet]
    public IActionResult Index()
    {
        ViewBag.AiAvailable = _ai.IsAvailable;
        return View();
    }

    [HttpPost, ValidateAntiForgeryToken, EnableRateLimiting("ai-assistant")]
    public async Task<IActionResult> Send([FromForm] AiChatRequest request, CancellationToken cancellationToken)
    {
        Response.Headers["Cache-Control"] = "no-store";

        if (!_ai.IsAvailable)
            return StatusCode(503, new { success = false, message = "The AI chat is currently unavailable. Please try again later." });

        if (!ModelState.IsValid || string.IsNullOrWhiteSpace(request.Message))
            return BadRequest(new { success = false, message = "Enter a message of up to 1,500 characters." });

        List<AiChatMessage> history;
        try
        {
            history = string.IsNullOrWhiteSpace(request.HistoryJson)
                ? new List<AiChatMessage>()
                : JsonSerializer.Deserialize<List<AiChatMessage>>(request.HistoryJson,
                    new JsonSerializerOptions(JsonSerializerDefaults.Web)) ?? new List<AiChatMessage>();
        }
        catch (JsonException)
        {
            return BadRequest(new { success = false, message = "The conversation history was invalid. Start a new chat." });
        }

        if (history.Count > 8 || history.Count % 2 != 0 ||
            history.Where((item, index) => item is null ||
                item.Role != (index % 2 == 0 ? "user" : "assistant") ||
                string.IsNullOrWhiteSpace(item.Content) || item.Content.Length > 1500).Any())
            return BadRequest(new { success = false, message = "The conversation is invalid or too long. Start a new chat." });

        history.Add(new AiChatMessage { Role = "user", Content = request.Message.Trim() });

        var answer = await _ai.ChatAsync(history, cancellationToken);
        if (string.IsNullOrWhiteSpace(answer))
            return StatusCode(503, new { success = false, message = "The AI could not generate a response. Please try again." });

        return Json(new { success = true, message = answer });
    }
}

public sealed class AiChatRequest
{
    [System.ComponentModel.DataAnnotations.Required]
    [System.ComponentModel.DataAnnotations.StringLength(1500, MinimumLength = 1)]
    public string Message { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.StringLength(16000)]
    public string HistoryJson { get; set; } = string.Empty;
}
