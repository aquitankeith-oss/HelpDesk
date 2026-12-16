using HelpDesk.Data;
using HelpDesk.Models;
using HelpDesk.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Services;

public class ContactService : IContactService
{
    private readonly ApplicationDbContext _db;
    private readonly IGoogleMailService _googleMail;

    public ContactService(ApplicationDbContext db, IGoogleMailService googleMail)
    {
        _db = db;
        _googleMail = googleMail;
    }

    public async Task SubmitAsync(ContactViewModel model)
    {
        // Only the visible form fields are copied. IsRead and SubmittedAt are set here.
        _db.ContactMessages.Add(new ContactMessage
        {
            Name = model.Name.Trim(),
            Email = model.Email.Trim(),
            Subject = model.Subject.Trim(),
            Message = model.Message.Trim(),
            SubmittedAt = DateTime.UtcNow,
            IsRead = false
        });

        await _db.SaveChangesAsync();
    }

    public async Task<MessageListViewModel> GetMessagesAsync(bool unreadOnly, int page)
    {
        var counts = await GetMessageCountsAsync();
        var query = _db.ContactMessages.AsNoTracking();
        if (unreadOnly)
        {
            query = query.Where(m => !m.IsRead);
        }

        var filteredCount = unreadOnly ? counts.UnreadCount : counts.TotalCount;
        var pages = Math.Max(1, (int)Math.Ceiling(filteredCount / (double)MessageListViewModel.PageSize));
        page = Math.Clamp(page, 1, pages);

        var items = await query
            .OrderByDescending(m => m.SubmittedAt)
            .Skip((page - 1) * MessageListViewModel.PageSize)
            .Take(MessageListViewModel.PageSize)
            .ToListAsync();

        return new MessageListViewModel
        {
            Messages = items,
            UnreadOnly = unreadOnly,
            Page = page,
            TotalCount = counts.TotalCount,
            UnreadCount = counts.UnreadCount,
            ReadCount = counts.ReadCount,
            FilteredCount = filteredCount
        };
    }

    private async Task<MessageCounts> GetMessageCountsAsync()
    {
        var countsByReadStatus = await _db.ContactMessages
            .AsNoTracking()
            .GroupBy(message => message.IsRead)
            .Select(group => new { IsRead = group.Key, Count = group.Count() })
            .ToDictionaryAsync(group => group.IsRead, group => group.Count);

        var unreadCount = countsByReadStatus.GetValueOrDefault(false);
        var readCount = countsByReadStatus.GetValueOrDefault(true);
        return new MessageCounts(readCount + unreadCount, unreadCount, readCount);
    }

    private sealed record MessageCounts(int TotalCount, int UnreadCount, int ReadCount);

    public async Task<ServiceResult> SetReadAsync(int id, bool isRead)
    {
        var message = await _db.ContactMessages.FirstOrDefaultAsync(m => m.ContactMessageId == id);
        if (message is null)
        {
            return ServiceResult.Fail("Message not found.");
        }

        message.IsRead = isRead;
        await _db.SaveChangesAsync();
        return ServiceResult.Ok(id);
    }

    public async Task<ServiceResult> SendReplyAsync(int id, int adminUserId, string replyBody)
    {
        var message = await _db.ContactMessages.FirstOrDefaultAsync(m => m.ContactMessageId == id);
        if (message is null) return ServiceResult.Fail("Message not found.");
        if (string.IsNullOrWhiteSpace(message.Email)) return ServiceResult.Fail("Visitor does not have an email address.");
        if (string.IsNullOrWhiteSpace(replyBody)) return ServiceResult.Fail("Please enter a reply before sending.");

        var subject = message.Subject.StartsWith("Re:", StringComparison.OrdinalIgnoreCase)
            ? message.Subject : $"Re: {message.Subject}";
        var sendResult = await _googleMail.SendAsync(adminUserId, message.Email.Trim(), subject, replyBody.Trim());
        if (!sendResult.Succeeded) return sendResult;

        // Mark as read only after Google accepts the message.
        message.IsRead = true;
        await _db.SaveChangesAsync();
        return ServiceResult.Ok(id);
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var message = await _db.ContactMessages.FirstOrDefaultAsync(m => m.ContactMessageId == id);
        if (message is null)
        {
            return ServiceResult.Fail("Message not found.");
        }

        _db.ContactMessages.Remove(message);
        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }
}
