using System.ComponentModel.DataAnnotations;
using EvilBrains.EvilCase.Api.Contract.Ai;
using EvilBrains.EvilCase.Domain.Ai;
using EvilBrains.EvilCase.Domain.Time;

namespace EvilBrains.EvilCase.App.Models;

internal sealed class AiSettingsEditModel : IValidatableObject
{
    private const string ModelGone = "Tento model už aplikace nenabízí. Vyberte jiný.";

    public bool IsEnabled { get; set; }

    /// <summary>
    /// USD as typed.
    /// </summary>
    [Required(ErrorMessage = "Zadejte měsíční strop")]
    public string MonthlyCap { get; set; } = "";

    /// <summary>
    /// By Prague clocks, as <see cref="PeriodTime"/>.
    /// </summary>
    [Required(ErrorMessage = "Zadejte datum")]
    public DateOnly? PeriodDay { get; set; }

    [Required(ErrorMessage = "Zadejte čas")]
    public TimeOnly? PeriodTime { get; set; }

    public string FastModel { get; set; } = "";

    public string StrongModel { get; set; } = "";

    public AiModelTier TranscriptionModel { get; set; }

    public bool IsScreeningEnabled { get; set; }

    /// <summary>
    /// The models the application offers; a chosen one may have left them since.
    /// </summary>
    public required IReadOnlyList<AiModelItem> Models { get; init; }

    public static AiSettingsEditModel Of(AiSettingsResponse settings)
    {
        var start = PragueTime.FromUtc(settings.PeriodStart).DateTime;

        return new()
        {
            IsEnabled = settings.IsEnabled,
            MonthlyCap = MoneyDisplay.Text(settings.MonthlyCap),
            PeriodDay = DateOnly.FromDateTime(start),
            PeriodTime = TimeOnly.FromDateTime(start),
            FastModel = settings.FastModel,
            StrongModel = settings.StrongModel,
            TranscriptionModel = settings.TranscriptionModel,
            IsScreeningEnabled = settings.IsScreeningEnabled,
            Models = settings.Models,
        };
    }

    /// <summary>
    /// Of a valid model.
    /// </summary>
    public AiSettingsEditRequest ToRequest()
    {
        return new()
        {
            IsEnabled = this.IsEnabled,
            MonthlyCap = MoneyDisplay.Parse(this.MonthlyCap).GetValueOrDefault(),
            PeriodStart = PragueTime.ToUtc(this.PeriodDay.GetValueOrDefault().ToDateTime(this.PeriodTime.GetValueOrDefault())),
            FastModel = this.FastModel,
            StrongModel = this.StrongModel,
            TranscriptionModel = this.TranscriptionModel,
            IsScreeningEnabled = this.IsScreeningEnabled,
        };
    }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (this.CapError() is { } capError)
            yield return new ValidationResult(capError, [nameof(this.MonthlyCap)]);

        if (this.PeriodDay is { Year: < 2000 or > 2099 })
            yield return new ValidationResult("Zadejte rok 2000 až 2099.", [nameof(this.PeriodDay)]);

        if (!this.Offers(this.FastModel))
            yield return new ValidationResult(ModelGone, [nameof(this.FastModel)]);

        if (!this.Offers(this.StrongModel))
            yield return new ValidationResult(ModelGone, [nameof(this.StrongModel)]);
    }

    public bool Offers(string modelId)
    {
        return this.Models.Any(model => string.Equals(model.ModelId, modelId, StringComparison.Ordinal));
    }

    private string? CapError()
    {
        return MoneyDisplay.Parse(this.MonthlyCap) switch
        {
            null => "Zadejte částku, například 50 nebo 50,00.",
            > AiLimits.MaxMonthlyCap => "Strop může být nejvýše 100 000 USD.",
            < 0.01m when this.IsEnabled => "Zapnutý AI asistent potřebuje strop nad nulou.",
            _ => null,
        };
    }
}
