using EvilBrains.EvilCase.Api.Contract.Contacts;

namespace EvilBrains.EvilCase.Business.Contacts;

public interface IContactReader
{
    public Task<ContactListResponse> ListContacts(ContactListRequest request, CancellationToken token);

    public Task<ContactListItem?> GetContact(Guid contactId, CancellationToken token);
}
