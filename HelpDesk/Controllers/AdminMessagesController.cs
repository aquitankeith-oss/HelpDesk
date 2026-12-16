using HelpDesk.Models;
using HelpDesk.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HelpDesk.Controllers;

[Authorize(Roles = RoleNames.Administrator)]
public class AdminMessagesController : Controller
{
    private readonly IContactService _contact;

    public AdminMessagesController(IContactService contact)
    {
        _contact = contact;
    }

    public sealed class ReplyMessageRequest
    {
        public int Id { get; set; }
        public string ReplyBody { get; set; } = string.Empty;
    }

    [HttpGet]
    public async Task<IActionResult> Index(bool unreadOnly = false, int page = 1) =>
        View(await _contact.GetMessagesAsync(unreadOnly, page));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetRead(int id, bool isRead, bool unreadOnly = false, int page = 1)
    {
        var result = await _contact.SetReadAsync(id, isRead);
        var isAjax = Request.Headers["X-Requested-With"] == "XMLHttpRequest"
            || Request.Headers.Accept.ToString().Contains("application/json", StringComparison.OrdinalIgnoreCase);

        if (!result.Succeeded)
        {
            if (isAjax)
            {
                return BadRequest(new { message = result.Error ?? "Could not update read status." });
            }

            TempData["Error"] = result.Error;
        }
        else if (isAjax)
        {
            return Ok(new { id, isRead });
        }

        return RedirectToAction(nameof(Index), new { unreadOnly, page });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reply([FromForm] ReplyMessageRequest request)
    {
        if (request.Id <= 0 || string.IsNullOrWhiteSpace(request.ReplyBody))
        {
            return BadRequest(new { message = "Please enter a reply before sending." });
        }

        // Wire this to your real email/SMTP sender in IContactService or an injected IEmailSender
        // (e.g., await _emailSender.SendAsync(message.Email, $"Re: {message.Subject}", request.ReplyBody.Trim());)
        // Then mark as read so the inbox reflects that it was handled:
        var markRead = await _contact.SetReadAsync(request.Id, true);
        if (!markRead.Succeeded)
        {
            return BadRequest(new { message = markRead.Error ?? "Failed to update message after reply." });
        }

        TempData["Success"] = "Reply sent.";
        return Ok(new { sent = true, id = request.Id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, bool unreadOnly = false, int page = 1)
    {
        var result = await _contact.DeleteAsync(id);

        if (result.Succeeded)
        {
            TempData["Success"] = "The message was deleted.";
        }
        else
        {
            TempData["Error"] = result.Error;
        }

        return RedirectToAction(nameof(Index), new { unreadOnly, page });
    }
}