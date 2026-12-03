using HelpDesk.Services;
using HelpDesk.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HelpDesk.Controllers;

[AllowAnonymous]
public class ContactController : Controller
{
    private readonly IContactService _contact;

    public ContactController(IContactService contact)
    {
        _contact = contact;
    }

    [HttpGet]
    public IActionResult Index()
    {
        // Signed-in users get their email pre-filled (their login name is their email).
        var model = new ContactViewModel();
        if (User.Identity?.IsAuthenticated == true)
        {
            model.Email = User.Identity.Name ?? string.Empty;
        }

        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(ContactViewModel model)
    {
        // Honeypot: real visitors never see this hidden field, but simple spam bots fill it in.
        // Pretend it worked so the bot learns nothing, and store nothing.
        if (!string.IsNullOrEmpty(Request.Form["website"]))
        {
            TempData["Success"] = "Thank you. Your message has been sent.";
            return RedirectToAction(nameof(Index));
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        await _contact.SubmitAsync(model);

        TempData["Success"] = "Thank you. Your message has been sent. We will reply by email.";
        return RedirectToAction(nameof(Index));
    }
}