using HelpDesk.Models;
using HelpDesk.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace HelpDesk.Controllers;

[Authorize(Roles = RoleNames.Administrator)]
public sealed class GoogleMailConnectionController : Controller
{
    private readonly IGoogleMailService _googleMail;
    private readonly UserManager<ApplicationUser> _userManager;

    public GoogleMailConnectionController(IGoogleMailService googleMail, UserManager<ApplicationUser> userManager)
    {
        _googleMail = googleMail;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Connect()
    {
        var admin = await _userManager.GetUserAsync(User);
        if (admin is null) return Challenge();
        var callbackUrl = Url.Action(nameof(Callback), "GoogleMailConnection", values: null, protocol: Request.Scheme);
        if (string.IsNullOrWhiteSpace(callbackUrl))
        {
            TempData["Error"] = "Could not create the Google authorization callback URL.";
            return RedirectToAction("Profile", "Account");
        }
        try
        {
            return Redirect(_googleMail.CreateAuthorizationUrl(admin.Id, callbackUrl));
        }
        catch (InvalidOperationException)
        {
            TempData["Error"] = "Google OAuth is not configured. Ask the system administrator to add the Google client credentials.";
            return RedirectToAction("Profile", "Account");
        }
    }

    [HttpGet]
    public async Task<IActionResult> Callback(string? code, string? state, string? error)
    {
        if (!string.IsNullOrWhiteSpace(error))
        {
            TempData["Error"] = "Google account connection was cancelled or denied.";
            return RedirectToAction("Profile", "Account");
        }
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(state))
        {
            TempData["Error"] = "Google did not return a valid authorization response.";
            return RedirectToAction("Profile", "Account");
        }

        var admin = await _userManager.GetUserAsync(User);
        if (admin is null) return Challenge();
        var callbackUrl = Url.Action(nameof(Callback), "GoogleMailConnection", values: null, protocol: Request.Scheme);
        if (string.IsNullOrWhiteSpace(callbackUrl))
        {
            TempData["Error"] = "Could not validate the Google callback URL.";
            return RedirectToAction("Profile", "Account");
        }

        var result = await _googleMail.CompleteAuthorizationAsync(admin.Id, code, state, callbackUrl);
        TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded
            ? "Your Gmail account is connected. Visitor replies will use this address."
            : result.Error;
        return RedirectToAction("Profile", "Account");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Disconnect()
    {
        var admin = await _userManager.GetUserAsync(User);
        if (admin is null) return Challenge();
        var result = await _googleMail.DisconnectAsync(admin.Id);
        TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded
            ? "Your Gmail account has been disconnected."
            : result.Error;
        return RedirectToAction("Profile", "Account");
    }
}
