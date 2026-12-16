using HelpDesk.ViewModels;

namespace HelpDesk.Services;

public interface IContactService
{
    Task SubmitAsync(ContactViewModel model);
    Task<MessageListViewModel> GetMessagesAsync(bool unreadOnly, int page);
    Task<ServiceResult> SetReadAsync(int id, bool isRead);
    Task<ServiceResult> SendReplyAsync(int id, int adminUserId, string replyBody);
    Task<ServiceResult> DeleteAsync(int id);
}
