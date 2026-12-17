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
