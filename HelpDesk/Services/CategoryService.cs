using HelpDesk.Data;
using HelpDesk.Models;
using HelpDesk.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Services;

public class CategoryService : ICategoryService
{
    private readonly ApplicationDbContext _db;

    public CategoryService(ApplicationDbContext db)
    {
        _db = db;
    }

    public Task<List<CategoryListItemViewModel>> GetAllAsync() =>
        _db.TicketCategories.AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CategoryListItemViewModel
            {
                CategoryId = c.CategoryId,
                Name = c.Name,
                Description = c.Description,
                IsActive = c.IsActive,
                TicketCount = c.Tickets.Count() // includes soft-deleted tickets, which still reference the category
            })
            .ToListAsync();

    public Task<CategoryFormViewModel?> GetAsync(int id) =>
        _db.TicketCategories.AsNoTracking()
            .Where(c => c.CategoryId == id)
            .Select(c => new CategoryFormViewModel
            {
                CategoryId = c.CategoryId,
                Name = c.Name,
                Description = c.Description,
                IsActive = c.IsActive
            })
            .FirstOrDefaultAsync();

    private static string NormalizeName(string name) =>
        string.Join(" ", name.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private async Task<bool> NameExistsAsync(string name, int? excludeId = null)
    {
        var names = await _db.TicketCategories.AsNoTracking()
            .Where(c => excludeId == null || c.CategoryId != excludeId.Value)
            .Select(c => c.Name).ToListAsync();
        return names.Any(existing => string.Equals(NormalizeName(existing), name, StringComparison.OrdinalIgnoreCase));
    }

    public async Task<ServiceResult> CreateAsync(CategoryFormViewModel model)
    {
        var name = NormalizeName(model.Name ?? string.Empty);
        if (name.Length == 0 || name.Length > 100)
            return ServiceResult.Fail("Category name must contain 1 to 100 characters.");

        if (await NameExistsAsync(name))
        {
            return ServiceResult.Fail("A category with this name already exists.");
        }

        var category = new TicketCategory
        {
            Name = name,
            Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim(),
            IsActive = model.IsActive
        };

        _db.TicketCategories.Add(category);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return ServiceResult.Fail("A category with this name already exists.");
        }

        return ServiceResult.Ok(category.CategoryId);
    }

    public async Task<ServiceResult> UpdateAsync(CategoryFormViewModel model)
    {
        var category = await _db.TicketCategories.FirstOrDefaultAsync(c => c.CategoryId == model.CategoryId);
        if (category is null)
        {
            return ServiceResult.Fail("Category not found.");
        }

        var name = NormalizeName(model.Name ?? string.Empty);
        if (name.Length == 0 || name.Length > 100)
            return ServiceResult.Fail("Category name must contain 1 to 100 characters.");

        if (await NameExistsAsync(name, category.CategoryId))
        {
            return ServiceResult.Fail("A category with this name already exists.");
        }

        // Employees must always have at least one category to choose from.
        if (category.IsActive && !model.IsActive &&
            !await _db.TicketCategories.AnyAsync(c => c.CategoryId != category.CategoryId && c.IsActive))
        {
            return ServiceResult.Fail("At least one category must stay active.");
        }

        category.Name = name;
        category.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();
        category.IsActive = model.IsActive;

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return ServiceResult.Fail("A category with this name already exists.");
        }

        return ServiceResult.Ok(category.CategoryId);
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var category = await _db.TicketCategories.FirstOrDefaultAsync(c => c.CategoryId == id);
        if (category is null)
        {
            return ServiceResult.Fail("Category not found.");
        }

        var used = await _db.SupportTickets.CountAsync(t => t.CategoryId == id);
        if (used > 0)
        {
            return ServiceResult.Fail(
                $"This category is used by {used} ticket(s) and cannot be deleted. Deactivate it instead.");
        }

        if (category.IsActive &&
            !await _db.TicketCategories.AnyAsync(c => c.CategoryId != id && c.IsActive))
        {
            return ServiceResult.Fail("At least one category must stay active.");
        }

        _db.TicketCategories.Remove(category);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return ServiceResult.Fail("This category is in use and cannot be deleted. Deactivate it instead.");
        }

        return ServiceResult.Ok();
    }
}