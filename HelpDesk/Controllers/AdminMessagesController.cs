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
        if (!result.Succeeded)
        {
            TempData["Error"] = result.Error;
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