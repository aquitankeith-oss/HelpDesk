using HelpDesk.Models;
using HelpDesk.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HelpDesk.Controllers;

[Authorize(Roles = RoleNames.Administrator)]
public class AdminMessagesController : Controller
{
    private readonly IContactService _contact;
    private readonly UserManager<ApplicationUser> _userManager;

    public AdminMessagesController(IContactService contact, UserManager<ApplicationUser> userManager)
    {
        _contact = contact;
        _userManager = userManager;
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
        if (request.Id <= 0)
        {
            return BadRequest(new { message = "The selected message could not be found." });
        }

        var replyBody = request.ReplyBody?.Trim();
        if (string.IsNullOrWhiteSpace(replyBody))
        {
            return BadRequest(new { message = "Please enter a reply before sending." });
        }

        if (replyBody.Length > 4000)
        {
            return BadRequest(new { message = "Your reply cannot exceed 4,000 characters." });
        }

        var admin = await _userManager.GetUserAsync(User);
        if (admin is null)
            return Unauthorized(new { message = "Your administrator session has expired. Please sign in again." });

        var result = await _contact.SendReplyAsync(request.Id, admin.Id, replyBody);
        if (!result.Succeeded)
        {
            return BadRequest(new { message = result.Error ?? "The reply could not be sent. Please try again." });
        }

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
