using System.ComponentModel;
using EvilBrains.EvilCase.Api.Contract.Contacts;
using EvilBrains.EvilCase.Api.Problems;
using EvilBrains.EvilCase.Business.Contacts;
using ModelContextProtocol.Server;

namespace EvilBrains.EvilCase.Api.Mcp;

[McpServerToolType]
internal static class ContactTools
{
    [McpServerTool(Name = "list_contacts", ReadOnly = true, OpenWorld = false)]
    [Description(
        "Lists the contacts (authorities, people, companies), one page at a time, with the total count the filter leaves. take "
            + "(1-100) is required, skip starts at 0. search matches the name and the data box id; kind narrows to one kind.")]
    public static async Task<ContactListResponse> ListContacts(
        IContactReader contacts, [Description("Paging, order and filters.")] ContactListRequest request, CancellationToken token)
    {
        McpProblem.Validate(request);

        return await contacts.ListContacts(request, token);
    }

    [McpServerTool(Name = "get_contact", ReadOnly = true, OpenWorld = false)]
    [Description("Reads one contact.")]
    public static async Task<ContactDetail> GetContact(IContactReader contacts, [Description("The contact.")] Guid contactId, CancellationToken token)
    {
        return await contacts.GetContactDetail(contactId, token) ?? throw McpProblem.Of(ContactProblems.NotFound);
    }

    [McpServerTool(Name = "create_contact", Destructive = false, OpenWorld = false)]
    [Description(
        "Creates a contact. name is required (at most 256 characters), dataBoxId at most 16, address at most 1024. Returns the "
            + "new contact.")]
    public static async Task<ContactListItem> CreateContact(IContactWriter writer, [Description("The new contact.")] ContactEditRequest request, CancellationToken token)
    {
        McpProblem.Validate(request);

        return await writer.CreateContact(request, token);
    }

    [McpServerTool(Name = "update_contact", Destructive = false, OpenWorld = false)]
    [Description(
        "Replaces every field of a contact; read it with get_contact first. name is required (at most 256 characters), dataBoxId "
            + "at most 16, address at most 1024.")]
    public static async Task<string> UpdateContact(
        IContactWriter writer, [Description("The contact.")] Guid contactId, [Description("The contact's new fields.")] ContactEditRequest request, CancellationToken token)
    {
        McpProblem.Validate(request);

        return McpProblem.Answer(OutcomeProblems.Of(await writer.UpdateContact(contactId, request, token)), "The contact was updated.");
    }

    [McpServerTool(Name = "delete_contact", Destructive = true, OpenWorld = false)]
    [Description("Deletes a contact no case or act names; a named one is refused. Cannot be undone.")]
    public static async Task<string> DeleteContact(IContactWriter writer, [Description("The contact.")] Guid contactId, CancellationToken token)
    {
        return McpProblem.Answer(OutcomeProblems.Of(await writer.DeleteContact(contactId, token)), "The contact was deleted.");
    }
}
