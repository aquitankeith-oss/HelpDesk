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
        var isAjax = string.Equals(Request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase)
                     || Request.Headers.Accept.ToString().Contains("application/json", StringComparison.OrdinalIgnoreCase);

        if (!string.IsNullOrEmpty(Request.Form["website"]))
        {
            const string botMsg = "Your message has been sent to the administrators.";
            if (isAjax)
            {
                return Json(new { success = true, message = botMsg });
            }

            TempData["Success"] = botMsg;
            return RedirectToAction("Index", "Home");
        }

        if (!ModelState.IsValid)
        {
            if (isAjax)
            {
                var firstError = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .FirstOrDefault() ?? "Please enter a valid email address and message.";
                return BadRequest(new { success = false, message = firstError });
            }

            return View(model);
        }

        await _contact.SubmitAsync(model);

        const string successMsg = "Your message has been sent to the administrators. We will reply by email.";
        if (isAjax)
        {
            return Json(new { success = true, message = successMsg });
        }

        TempData["Success"] = successMsg;
        return RedirectToAction("Index", "Home");
    }
}
