using EvilBrains.ApiClient;
using EvilBrains.EvilCase.Api.Contract.Contacts;
using EvilBrains.EvilCase.Api.Problems;
using EvilBrains.EvilCase.Business.Contacts;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EvilBrains.EvilCase.Api.Controllers;

[ApiController]
[GenerateApiClient]
[Route("api/contacts")]
public class ContactsController : ControllerBase
{
    [HttpGet("")]
    public async Task<ContactListResponse> ListContacts([FromServices] IContactReader contacts, [FromQuery] ContactListRequest request, CancellationToken token)
    {
        return await contacts.ListContacts(request, token);
    }

    [HttpPost("")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ContactListItem>> CreateContact([FromServices] IContactWriter writer, [FromBody] ContactEditRequest request, CancellationToken token)
    {
        var created = await writer.CreateContact(request, token);

        return this.CreatedAtAction(nameof(this.GetContact), new { contactId = created.ContactId }, created);
    }

    [HttpGet("{contactId:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ContactDetail>> GetContact([FromServices] IContactReader contacts, [FromRoute] Guid contactId, CancellationToken token)
    {
        var contact = await contacts.GetContactDetail(contactId, token);

        return contact is null
            ? this.Problem(statusCode: StatusCodes.Status404NotFound, title: ContactProblems.NotFound)
            : this.Ok(contact);
    }

    [HttpPut("{contactId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> EditContact([FromServices] IContactWriter writer, [FromRoute] Guid contactId, [FromBody] ContactEditRequest request, CancellationToken token)
    {
        return this.Answer(OutcomeProblems.Of(await writer.UpdateContact(contactId, request, token)));
    }

    [HttpDelete("{contactId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult> DeleteContact([FromServices] IContactWriter writer, [FromRoute] Guid contactId, CancellationToken token)
    {
        return this.Answer(OutcomeProblems.Of(await writer.DeleteContact(contactId, token)));
    }
}
