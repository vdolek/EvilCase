using EvilBrains.EvilCase.Api.Client;
using EvilBrains.EvilCase.Api.Contract.Contacts;
using EvilBrains.EvilCase.App.Files;
using EvilBrains.EvilCase.App.Models;
using EvilBrains.EvilCase.Domain.Acts;
using EvilBrains.EvilCase.Formats;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;

namespace EvilBrains.EvilCase.App.Pages;

/// <summary>
/// A data message as the main file prefills the act (SDD-010): its subject, and as received the delivery day, the
/// sender's reference number, incoming direction and the contact of the sender's data box, without one the case's; as
/// sent, known by a contact of the recipient's data box only, the day of dispatch, outgoing direction and that contact.
/// A field the user changed keeps the user's value.
/// </summary>
public partial class NewAct
{
    private const int BoxMatches = 10;

    // The values the form last prefilled; a field that differs from its value is the user's own.
    private DateOnly prefilledDate;

    private string prefilledExternalActNumber = "";

    private ActDirection? prefilledDirection;

    private ContactListItem? prefilledContact;

    /// <summary>
    /// The message of a ZFO main file with the existing contact of the other party's data box; <see langword="null"/>
    /// for any other file, a delivery receipt included.
    /// </summary>
    private async Task<DataMessagePrefill?> ReadDataMessage(HeldFile file)
    {
        if (FileTypeDisplay.Preview(file.Name) != FilePreviewKind.DataMessage || file.Size > DataMessageZfo.MaxBytes)
            return null;

        byte[] content;

        try
        {
            content = await this.BrowserFiles.ReadHeldFile(file.Id, CancellationToken.None);
        }
        catch (JSException exception)
        {
            this.Logger.LogWarning(exception, "Reading the data message of the new act's main file failed");

            return null;
        }

        var message = DataMessageZfo.ParseOrDefault(content);

        if (message is not { Kind: DataMessageKind.Message })
            return null;

        if (await this.BoxContact(message.Sender.BoxId) is { } sender)
        {
            return new DataMessagePrefill(
                message.Subject, message.Accepted ?? message.Delivered, message.SenderRefNumber, ActDirection.Incoming, sender);
        }

        if (await this.BoxContact(message.Recipient.BoxId) is { } recipient)
            return new DataMessagePrefill(message.Subject, message.Delivered, ExternalActNumber: "", ActDirection.Outgoing, recipient);

        return new DataMessagePrefill(
            message.Subject, message.Accepted ?? message.Delivered, message.SenderRefNumber, ActDirection.Incoming, Contact: null);
    }

    private async Task<ContactListItem?> BoxContact(string boxId)
    {
        if (boxId.Length == 0)
            return null;

        try
        {
            var response = await this.ContactsClient.ListContacts(new ContactListRequest { Search = boxId, Take = BoxMatches }, CancellationToken.None);

            return response.Items.FirstOrDefault(contact => string.Equals(contact.DataBoxId, boxId, StringComparison.OrdinalIgnoreCase));
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException)
        {
            this.Logger.LogWarning(exception, "Looking up the contact of a data message's data box failed");

            return null;
        }
    }

    private void PrefillFromDataMessage(DataMessagePrefill message)
    {
        if (message.Date is { } date && this.model.Date == this.prefilledDate)
        {
            this.prefilledDate = DateOnly.FromDateTime(date.LocalDateTime);
            this.model.Date = this.prefilledDate;
            this.editContext.NotifyFieldChanged(FieldIdentifier.Create(() => this.model.Date));
        }

        if (string.Equals(this.model.ExternalActNumber ?? "", this.prefilledExternalActNumber, StringComparison.Ordinal))
        {
            this.prefilledExternalActNumber = message.ExternalActNumber;
            this.model.ExternalActNumber = this.prefilledExternalActNumber;
            this.editContext.NotifyFieldChanged(FieldIdentifier.Create(() => this.model.ExternalActNumber));
        }

        var contact = message.Contact ?? this.caseDetail?.Contact;

        // The form takes a direction only together with a contact.
        if (this.model.Direction == this.prefilledDirection)
        {
            this.prefilledDirection = contact is null ? null : message.Direction;
            this.model.Direction = this.prefilledDirection;
        }

        if (this.model.Contact?.ContactId == this.prefilledContact?.ContactId)
        {
            this.prefilledContact = contact;
            this.model.Contact = this.prefilledContact;
        }
    }

    private sealed record DataMessagePrefill(string Subject, DateTimeOffset? Date, string ExternalActNumber, ActDirection Direction, ContactListItem? Contact);
}
