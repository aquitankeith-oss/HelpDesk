using HelpDesk.Data;
using HelpDesk.Models;
using HelpDesk.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Controllers;

public class AccountController : Controller
{
    // One generic message for every login failure, so attackers cannot tell
    // whether an email exists.
    private const string InvalidLoginMessage = "Invalid email or password, or the account is inactive.";

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ApplicationDbContext _db;
    private readonly ILogger<AccountController> _logger;

    public AccountController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        ApplicationDbContext db,
        ILogger<AccountController> logger)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _db = db;
        _logger = logger;
    }

    // ---------- Register ----------

    [HttpGet, AllowAnonymous]
    public async Task<IActionResult> Register()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        var model = new RegisterViewModel();
        await LoadDepartmentsAsync(model);
        return View(model);
    }

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        // The dropdown value comes from the browser, so confirm it is a real, active department.
        if (!await _db.Departments.AnyAsync(d => d.DepartmentId == model.DepartmentId && d.IsActive))
        {
            ModelState.AddModelError(nameof(model.DepartmentId), "Please select a valid department.");
        }

        if (!ModelState.IsValid)
        {
            await LoadDepartmentsAsync(model);
            return View(model);
        }

        var email = model.Email.Trim();
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = model.FullName.Trim(),
            DepartmentId = model.DepartmentId,
            IsActive = true,
            EmailConfirmed = true // no email confirmation flow in this project
        };

        var result = await _userManager.CreateAsync(user, model.Password);
        if (!result.Succeeded)
        {
            var duplicateReported = false;
            foreach (var error in result.Errors)
            {
                if (error.Code is "DuplicateEmail" or "DuplicateUserName")
                {
                    if (!duplicateReported)
                    {
                        ModelState.AddModelError(nameof(model.Email), "An account with this email address already exists.");
                        duplicateReported = true;
                    }
                }
                else
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }

            await LoadDepartmentsAsync(model);
            return View(model);
        }

        // Self-registration always creates an Employee. The role is never taken from the form.
        var roleResult = await _userManager.AddToRoleAsync(user, RoleNames.Employee);
        if (!roleResult.Succeeded)
        {
            _logger.LogError("Could not assign Employee role to {Email}", email);
            await _userManager.DeleteAsync(user); // do not leave a role-less account behind
            ModelState.AddModelError(string.Empty, "We could not complete your registration. Please try again.");
            await LoadDepartmentsAsync(model);
            return View(model);
        }

        await _signInManager.SignInAsync(user, isPersistent: false);
        return RedirectToAction("Index", "Home");
    }

    // ---------- Login / Logout ----------

    [HttpGet, AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginViewModel());
    }

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await _userManager.FindByEmailAsync(model.Email.Trim());
        if (user is null || !user.IsActive)
        {
            ModelState.AddModelError(string.Empty, InvalidLoginMessage);
            return View(model);
        }

        var result = await _signInManager.PasswordSignInAsync(
            user, model.Password, model.RememberMe, lockoutOnFailure: true);

        if (result.Succeeded)
        {
            user.LastLoginAt = DateTime.UtcNow;
            await _userManager.UpdateAsync(user);

            // Only follow return URLs that point back to this site (prevents open-redirect attacks).
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }

            return RedirectToAction("Index", "Home");
        }

        if (result.IsLockedOut)
        {
            _logger.LogWarning("Account locked out: {Email}", user.Email);
            ModelState.AddModelError(string.Empty, "Too many failed attempts. Please try again in a few minutes.");
            return View(model);
        }

        ModelState.AddModelError(string.Empty, InvalidLoginMessage);
        return View(model);
    }

    // POST only, with an anti-forgery token, so another site cannot log users out.
    [HttpPost, Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    [HttpGet, AllowAnonymous]
    public IActionResult AccessDenied() => View();

    // ---------- Helpers ----------

    private async Task LoadDepartmentsAsync(RegisterViewModel model)
    {
        var departments = await _db.Departments
            .AsNoTracking()
            .Where(d => d.IsActive)
            .OrderBy(d => d.Name)
            .Select(d => new { d.DepartmentId, d.Name })
            .ToListAsync();

        model.Departments = departments
            .Select(d => new SelectListItem(d.Name, d.DepartmentId.ToString()))
            .ToList();
    }
}