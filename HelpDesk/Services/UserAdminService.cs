using HelpDesk.Data;
using HelpDesk.Models;
using HelpDesk.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Services;

public class UserAdminService : IUserAdminService
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    private static readonly int[] OpenStatusIds =
    {
        TicketStatusIds.New, TicketStatusIds.InProgress, TicketStatusIds.WaitingForUser
    };

    public UserAdminService(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    // ---------- Reading ----------

    public async Task<(IReadOnlyList<UserListItemViewModel> Items, int TotalCount)> GetUsersAsync(UserListFilter filter, int currentUserId)
    {
        var query = _db.Users.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            query = query.Where(u => u.FullName.Contains(term) || u.Email!.Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(filter.Role) && RoleNames.All.Contains(filter.Role))
        {
            var roleId = await _db.Roles.Where(r => r.Name == filter.Role).Select(r => r.Id).FirstOrDefaultAsync();
            query = query.Where(u => _db.UserRoles.Any(ur => ur.UserId == u.Id && ur.RoleId == roleId));
        }

        if (filter.Status == "active")
        {
            query = query.Where(u => u.IsActive);
        }
        else if (filter.Status == "inactive")
        {
            query = query.Where(u => !u.IsActive);
        }

        var total = await query.CountAsync();
        var pages = Math.Max(1, (int)Math.Ceiling(total / (double)UserListFilter.PageSize));
        filter.Page = Math.Clamp(filter.Page, 1, pages);

        var descending = string.Equals(filter.SortDirection, "desc", StringComparison.OrdinalIgnoreCase);
        var sortedQuery = query.OrderByDescending(u => u.Id == currentUserId);
        switch (filter.SortBy?.ToLowerInvariant())
        {
            case "email":
                sortedQuery = descending
                    ? sortedQuery.ThenByDescending(u => u.Email).ThenBy(u => u.Id)
                    : sortedQuery.ThenBy(u => u.Email).ThenBy(u => u.Id);
                break;
            case "department":
                sortedQuery = descending
                    ? sortedQuery.ThenByDescending(u => u.Department.Name).ThenBy(u => u.Id)
                    : sortedQuery.ThenBy(u => u.Department.Name).ThenBy(u => u.Id);
                break;
            case "role":
                sortedQuery = descending
                    ? sortedQuery.ThenByDescending(u => _db.UserRoles
                        .Where(ur => ur.UserId == u.Id)
                        .Join(_db.Roles, ur => ur.RoleId, role => role.Id, (ur, role) => role.Name)
                        .OrderBy(name => name)
                        .FirstOrDefault()).ThenBy(u => u.Id)
                    : sortedQuery.ThenBy(u => _db.UserRoles
                        .Where(ur => ur.UserId == u.Id)
                        .Join(_db.Roles, ur => ur.RoleId, role => role.Id, (ur, role) => role.Name)
                        .OrderBy(name => name)
                        .FirstOrDefault()).ThenBy(u => u.Id);
                break;
            case "status":
                sortedQuery = descending
                    ? sortedQuery.ThenByDescending(u => u.IsActive ? 0 : 1).ThenBy(u => u.Id)
                    : sortedQuery.ThenBy(u => u.IsActive ? 0 : 1).ThenBy(u => u.Id);
                break;
            case "lastlogin":
                sortedQuery = descending
                    ? sortedQuery.ThenByDescending(u => u.LastLoginAt).ThenBy(u => u.Id)
                    : sortedQuery.ThenBy(u => u.LastLoginAt).ThenBy(u => u.Id);
                break;
            default:
                filter.SortBy = "name";
                sortedQuery = descending
                    ? sortedQuery.ThenByDescending(u => u.FullName).ThenBy(u => u.Id)
                    : sortedQuery.ThenBy(u => u.FullName).ThenBy(u => u.Id);
                break;
        }

        filter.SortDirection = descending ? "desc" : "asc";
        var users = await sortedQuery
            .Skip((filter.Page - 1) * UserListFilter.PageSize)
            .Take(UserListFilter.PageSize)
            .Select(u => new UserListItemViewModel
            {
                Id = u.Id,
                IsCurrentUser = u.Id == currentUserId,
                FullName = u.FullName,
                Email = u.Email ?? string.Empty,
                DepartmentName = u.Department.Name,
                IsActive = u.IsActive,
                CreatedAt = u.CreatedAt,
                LastLoginAt = u.LastLoginAt
            })
            .ToListAsync();

        // Roles for just this page of users, in one query.
        var ids = users.Select(u => u.Id).ToList();
        var roleRows = await (from ur in _db.UserRoles
                              join r in _db.Roles on ur.RoleId equals r.Id
                              where ids.Contains(ur.UserId)
                              select new { ur.UserId, RoleName = r.Name })
            .ToListAsync();

        foreach (var user in users)
        {
            user.Roles = roleRows
                .Where(x => x.UserId == user.Id)
                .Select(x => x.RoleName!)
                .OrderBy(n => n)
                .ToList();
        }

        return (users, total);
    }

    public async Task<EditUserViewModel?> GetForEditAsync(int userId)
    {
        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
        if (user is null)
        {
            return null;
        }

        var roles = await _userManager.GetRolesAsync(user);
        var profile = await _db.TechnicianProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == userId);

        return new EditUserViewModel
        {
            Id = user.Id,
            Email = user.Email ?? string.Empty,
            FullName = user.FullName,
            DepartmentId = user.DepartmentId,
            IsActive = user.IsActive,
            SelectedRole = ResolveSingleRole(roles),
            Specialization = profile?.Specialization,
            IsAvailable = profile?.IsAvailable ?? true
        };
    }

    public async Task<UserDetailsViewModel?> GetDetailsAsync(int userId, int ticketPage = 1)
    {
        var model = await _db.Users.AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new UserDetailsViewModel
            {
                Id = u.Id,
                FullName = u.FullName,
                Email = u.Email ?? string.Empty,
                PhoneNumber = u.PhoneNumber,
                DepartmentName = u.Department.Name,
                IsActive = u.IsActive,
                CreatedAt = u.CreatedAt,
                LastLoginAt = u.LastLoginAt,
                LockoutEnd = u.LockoutEnd
            })
            .FirstOrDefaultAsync();

        if (model is null)
        {
            return null;
        }

        var roleNames = await (from ur in _db.UserRoles
                               join r in _db.Roles on ur.RoleId equals r.Id
                               where ur.UserId == userId
                               orderby r.Name
                               select r.Name)
            .ToListAsync();
        model.Roles = roleNames.Where(n => n != null).Select(n => n!).ToList();

        var profile = await _db.TechnicianProfiles.AsNoTracking()
            .Where(p => p.UserId == userId)
            .Select(p => new { p.Specialization, p.IsAvailable })
            .FirstOrDefaultAsync();

        if (profile is not null && model.Roles.Contains(RoleNames.Technician))
        {
            model.IsTechnician = true;
            model.Specialization = profile.Specialization;
            model.IsAvailable = profile.IsAvailable;
            model.OpenAssignedTickets = await _db.TicketAssignments.CountAsync(a =>
                a.TechnicianId == userId && a.UnassignedAt == null && !a.Ticket.IsDeleted &&
                OpenStatusIds.Contains(a.Ticket.StatusId));
        }

        model.TicketsRequested = await _db.SupportTickets
            .CountAsync(t => t.RequesterId == userId && !t.IsDeleted);
        model.OpenTicketsRequested = await _db.SupportTickets
            .CountAsync(t => t.RequesterId == userId && !t.IsDeleted && OpenStatusIds.Contains(t.StatusId));

        model.TicketPage = Math.Clamp(ticketPage, 1, model.TicketTotalPages);

        model.RecentTickets = await _db.SupportTickets.AsNoTracking()
            .Where(t => t.RequesterId == userId && !t.IsDeleted)
            .OrderByDescending(t => t.CreatedAt).ThenByDescending(t => t.TicketId)
            .Skip((model.TicketPage - 1) * UserDetailsViewModel.TicketPageSize)
            .Take(UserDetailsViewModel.TicketPageSize)
            .Select(t => new UserTicketViewModel
            {
                TicketId = t.TicketId,
                Title = t.Title,
                StatusId = t.StatusId,
                StatusName = t.StatusId == TicketStatusIds.WaitingForUser ? "Awaiting User Response" : t.Status.Name,
                CreatedAt = t.CreatedAt
            })
            .ToListAsync();

        return model;
    }

    public Task<string?> GetFullNameAsync(int userId) =>
        _db.Users.AsNoTracking().Where(u => u.Id == userId).Select(u => (string?)u.FullName).FirstOrDefaultAsync();

    public async Task<List<SelectListItem>> GetDepartmentOptionsAsync(int? includeDepartmentId = null)
    {
        var rows = await _db.Departments.AsNoTracking()
            .Where(d => d.IsActive || d.DepartmentId == includeDepartmentId)
            .OrderBy(d => d.Name)
            .Select(d => new { d.DepartmentId, d.Name })
            .ToListAsync();

        return rows.Select(r => new SelectListItem(r.Name, r.DepartmentId.ToString())).ToList();
    }

    // ---------- Writing ----------

    public async Task<ServiceResult> CreateAsync(CreateUserViewModel model)
    {
        var selectedRole = AdminRoleOptions.All.Contains(model.SelectedRole) ? model.SelectedRole : null;
        if (selectedRole is null)
        {
            return ServiceResult.Fail("Please select a valid role.");
        }

        if (!await _db.Departments.AnyAsync(d => d.DepartmentId == model.DepartmentId && d.IsActive))
        {
            return ServiceResult.Fail("Please select a valid department.");
        }

        // The user, their single role, and the technician profile are saved together, or not at all.
        await using var transaction = await _db.Database.BeginTransactionAsync();

        var email = model.Email.Trim();
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = model.FullName.Trim(),
            DepartmentId = model.DepartmentId,
            IsActive = true,
            EmailConfirmed = true
        };

        var created = await _userManager.CreateAsync(user, model.Password);
        if (!created.Succeeded)
        {
            return ServiceResult.Fail(Describe(created));
        }

        var roleAdded = await _userManager.AddToRoleAsync(user, selectedRole);
        if (!roleAdded.Succeeded)
        {
            return ServiceResult.Fail(Describe(roleAdded));
        }

        if (selectedRole == RoleNames.Technician)
        {
            _db.TechnicianProfiles.Add(new TechnicianProfile
            {
                UserId = user.Id,
                Specialization = string.IsNullOrWhiteSpace(model.Specialization) ? null : model.Specialization.Trim(),
                IsAvailable = true
            });
            await _db.SaveChangesAsync();
        }

        await transaction.CommitAsync();
        return ServiceResult.Ok(user.Id);
    }

    public async Task<ServiceResult> UpdateAsync(int adminId, EditUserViewModel model)
    {
        var user = await _userManager.FindByIdAsync(model.Id.ToString());
        if (user is null)
        {
            return ServiceResult.Fail("User not found.");
        }

        var selectedRole = AdminRoleOptions.All.Contains(model.SelectedRole) ? model.SelectedRole : null;
        if (selectedRole is null)
        {
            return ServiceResult.Fail("Please select a valid role.");
        }

        if (!await _db.Departments.AnyAsync(d =>
                d.DepartmentId == model.DepartmentId && (d.IsActive || d.DepartmentId == user.DepartmentId)))
        {
            return ServiceResult.Fail("Please select a valid department.");
        }

        var currentRoles = await _userManager.GetRolesAsync(user);
        var wasAdmin = currentRoles.Contains(RoleNames.Administrator);
        var wasTechnician = currentRoles.Contains(RoleNames.Technician);
        var willBeAdmin = selectedRole == RoleNames.Administrator;
        var willBeTechnician = selectedRole == RoleNames.Technician;
        var deactivating = user.IsActive && !model.IsActive;

        // Safety rules: an administrator can never lock themselves or the system out.
        if (user.Id == adminId)
        {
            if (!model.IsActive)
            {
                return ServiceResult.Fail("You cannot deactivate your own account.");
            }

            if (!willBeAdmin)
            {
                return ServiceResult.Fail("You cannot remove your own Administrator role.");
            }
        }

        if (wasAdmin && (!willBeAdmin || deactivating) && await CountOtherActiveAdministratorsAsync(user.Id) == 0)
        {
            return ServiceResult.Fail("There must always be at least one active administrator.");
        }

        // A technician who still owns open tickets must be relieved first, so no ticket is orphaned.
        if (wasTechnician && (!willBeTechnician || deactivating))
        {
            var openTickets = await _db.TicketAssignments
                .CountAsync(a => a.TechnicianId == user.Id && a.UnassignedAt == null);
            if (openTickets > 0)
            {
                return ServiceResult.Fail(
                    $"This technician still has {openTickets} active ticket(s). Reassign them before deactivating or removing the Technician role.");
            }
        }

        await using var transaction = await _db.Database.BeginTransactionAsync();

        var activeChanged = user.IsActive != model.IsActive;
        user.FullName = model.FullName.Trim();
        user.DepartmentId = model.DepartmentId;
        user.IsActive = model.IsActive;

        var updated = await _userManager.UpdateAsync(user);
        if (!updated.Succeeded)
        {
            return ServiceResult.Fail(Describe(updated));
        }

        var rolesChanged = currentRoles.Count != 1 || !currentRoles.Contains(selectedRole);
        if (rolesChanged)
        {
            var toRemove = currentRoles.Where(r => r != selectedRole).ToList();
            if (toRemove.Count > 0)
            {
                var removed = await _userManager.RemoveFromRolesAsync(user, toRemove);
                if (!removed.Succeeded)
                {
                    return ServiceResult.Fail(Describe(removed));
                }
            }

            if (!currentRoles.Contains(selectedRole))
            {
                var added = await _userManager.AddToRoleAsync(user, selectedRole);
                if (!added.Succeeded)
                {
                    return ServiceResult.Fail(Describe(added));
                }
            }
        }

        // The profile marks authorized IT staff. It is never deleted (assignment history points to it).
        var profile = await _db.TechnicianProfiles.FirstOrDefaultAsync(p => p.UserId == user.Id);
        if (willBeTechnician)
        {
            var specialization = string.IsNullOrWhiteSpace(model.Specialization) ? null : model.Specialization.Trim();
            if (profile is null)
            {
                _db.TechnicianProfiles.Add(new TechnicianProfile
                {
                    UserId = user.Id,
                    Specialization = specialization,
                    IsAvailable = model.IsAvailable
                });
            }
            else
            {
                profile.Specialization = specialization;
                profile.IsAvailable = model.IsAvailable;
            }
        }
        else if (profile is not null)
        {
            profile.IsAvailable = false;
        }

        await _db.SaveChangesAsync();

        // Changing the security stamp makes the user's existing login cookie invalid,
        // so a deactivation or role change takes effect immediately.
        if (activeChanged || rolesChanged)
        {
            await _userManager.UpdateSecurityStampAsync(user);
        }

        await transaction.CommitAsync();
        return ServiceResult.Ok(user.Id);
    }

    public async Task<ServiceResult> ResetPasswordAsync(int userId, string newPassword)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return ServiceResult.Fail("User not found.");
        }

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var result = await _userManager.ResetPasswordAsync(user, token, newPassword);
        if (!result.Succeeded)
        {
            return ServiceResult.Fail(Describe(result));
        }

        // A reset also clears any lockout from failed attempts.
        await _userManager.SetLockoutEndDateAsync(user, null);
        await _userManager.ResetAccessFailedCountAsync(user);

        return ServiceResult.Ok(user.Id);
    }

    // ---------- Helpers ----------

    private static string ResolveSingleRole(IEnumerable<string> roles)
    {
        var list = roles.ToList();
        if (list.Contains(RoleNames.Administrator)) return RoleNames.Administrator;
        if (list.Contains(RoleNames.Technician)) return RoleNames.Technician;
        return list.FirstOrDefault() ?? RoleNames.Employee;
    }

    private async Task<int> CountOtherActiveAdministratorsAsync(int excludeUserId)
    {
        var adminRoleId = await _db.Roles
            .Where(r => r.Name == RoleNames.Administrator)
            .Select(r => r.Id)
            .FirstAsync();

        return await _db.Users.CountAsync(u =>
            u.IsActive && u.Id != excludeUserId &&
            _db.UserRoles.Any(ur => ur.UserId == u.Id && ur.RoleId == adminRoleId));
    }

    private static string Describe(IdentityResult result) =>
        string.Join(" ", result.Errors.Select(e => e.Description));
}