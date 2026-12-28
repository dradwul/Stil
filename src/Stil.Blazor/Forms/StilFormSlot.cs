using System.Globalization;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Components.Forms;

namespace Stil.Blazor.Components;

/// <summary>
/// A field of a form with its answer, as the properties that the inputs of <c>StilJsonForm</c> bind
/// to. Each field has its own slot, so the edit context can tell them apart.
/// </summary>
internal sealed class StilFormSlot(StilFormField field, StilFormAnswers answers, string id)
{
    private string? _typed;
    private StilSignature? _signature;
    private JsonNode? _signatureNode;

    public StilFormField Field { get; } = field;

    /// <summary>The id of the control.</summary>
    public string Id { get; } = id;

    /// <summary>The user has changed the field, or tried to go on, so its error shows.</summary>
    public bool Touched { get; set; }

    /// <summary>The field has typed text that is not a number.</summary>
    public bool NotANumber => _typed is not null;

    /// <summary>What the edit context calls the field: the property its input is bound to.</summary>
    public FieldIdentifier Identifier => new(this, Field.Type switch
    {
        StilFormFieldType.Number => nameof(Number),
        StilFormFieldType.Date => nameof(Date),
        StilFormFieldType.Time => nameof(Time),
        StilFormFieldType.Choices => nameof(Chosen),
        StilFormFieldType.Checkbox => nameof(Checked),
        StilFormFieldType.Rating => nameof(Rating),
        StilFormFieldType.File => nameof(Files),
        StilFormFieldType.Signature => nameof(Signature),
        _ => nameof(Text),
    });

    public string? Text
    {
        get => answers.GetText(Field.Key);
        set => answers.Set(Field.Key, string.IsNullOrEmpty(value) ? null : value);
    }

    /// <summary>A number as text in the current culture. Text that is not a number stays, so it can be corrected.</summary>
    public string? Number
    {
        get => _typed ?? answers.GetNumber(Field.Key)?.ToString("0.############################", CultureInfo.CurrentCulture);
        set
        {
            var number = ParseNumber(value, CultureInfo.CurrentCulture);
            _typed = number is null && !string.IsNullOrWhiteSpace(value) ? value : null;
            answers.Set(Field.Key, number);
        }
    }

    public DateOnly? Date
    {
        get => answers.GetDate(Field.Key);
        set => answers.Set(Field.Key, value);
    }

    public TimeOnly? Time
    {
        get => answers.GetTime(Field.Key);
        set => answers.Set(Field.Key, value);
    }

    public bool Checked
    {
        get => answers.GetBool(Field.Key);
        set => answers.Set(Field.Key, value);
    }

    public int? Rating
    {
        get => answers.GetNumber(Field.Key) is { } score && score >= 1 && score <= 100 ? (int)score : null;
        set => answers.Set(Field.Key, value);
    }

    public IReadOnlyCollection<string>? Chosen
    {
        get => answers.GetList(Field.Key);
        set => answers.Set(Field.Key, value is { Count: > 0 } ? value : null);
    }

    /// <summary>The same object until the answer changes, since the signature pad redraws for a new one.</summary>
    public StilSignature? Signature
    {
        get
        {
            var node = answers.Values[Field.Key];
            if (!ReferenceEquals(node, _signatureNode))
            {
                _signatureNode = node;
                _signature = answers.GetSignature(Field.Key);
            }

            return _signature;
        }
        set
        {
            answers.Set(Field.Key, value is { HasContent: true } ? value : null);
            _signatureNode = answers.Values[Field.Key];
            _signature = value;
        }
    }

    /// <summary>The files chosen in the browser.</summary>
    public IReadOnlyList<IBrowserFile> Files { get; private set; } = [];

    /// <summary>The files the answer had from before, such as those of a saved answer.</summary>
    public IReadOnlyList<StilFormFile> SavedFiles { get; private set; } = field.Type == StilFormFieldType.File ? answers.GetFiles(field.Key) : [];

    public void SetFiles(IReadOnlyList<StilFormFile> saved, IReadOnlyList<IBrowserFile> files)
    {
        SavedFiles = saved;
        Files = files;
        List<StilFormFile> all = [.. saved, .. files.Select(file => new StilFormFile(file.Name, file.Size, string.IsNullOrEmpty(file.ContentType) ? null : file.ContentType))];
        answers.Set(Field.Key, all.Count > 0 ? all : null);
    }

    /// <summary>
    /// Reads a typed number: "1200,5" and "1 200,5" in Swedish, "1,200.5" in English. A separator that
    /// could be meant as something else ("1,5" in English) is not guessed at. Null when it is not a number.
    /// </summary>
    internal static decimal? ParseNumber(string? text, CultureInfo culture)
    {
        text = string.Concat((text ?? "").Where(c => !char.IsWhiteSpace(c))).Replace('\u2212', '-');
        if (text.Length == 0)
        {
            return null;
        }

        var format = culture.NumberFormat;
        var parts = text.Split(format.NumberDecimalSeparator);
        if (parts.Length > 2)
        {
            return null;
        }

        // "1.200.000": each group after the first has three digits.
        var group = format.NumberGroupSeparator;
        if (group.Length > 0 && !string.IsNullOrWhiteSpace(group) && parts[0].Contains(group, StringComparison.Ordinal))
        {
            var groups = parts[0].TrimStart('-', '+').Split(group);
            if (groups[0].Length is 0 or > 3 || groups.Skip(1).Any(digits => digits.Length != 3))
            {
                return null;
            }

            parts[0] = parts[0].Replace(group, "", StringComparison.Ordinal);
        }

        // A point is also a decimal point where it does not group digits, as in Swedish.
        return decimal.TryParse(string.Join('.', parts), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number)
            ? number
            : null;
    }
}
