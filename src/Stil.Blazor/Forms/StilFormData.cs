using System.Text.Json.Serialization;

namespace Stil.Blazor.Components;

/// <summary>What a <see cref="StilFormField"/> asks for, which decides its input and its answer.</summary>
public enum StilFormFieldType
{
    /// <summary>A line of text. The answer is a string.</summary>
    Text,

    /// <summary>Text over several lines. The answer is a string.</summary>
    LongText,

    /// <summary>An e-mail address. The answer is a string.</summary>
    Email,

    /// <summary>A number. The answer is a number.</summary>
    Number,

    /// <summary>A date. The answer is a string, <c>2026-12-28</c>.</summary>
    Date,

    /// <summary>A time of day. The answer is a string, <c>14:30</c>.</summary>
    Time,

    /// <summary>One of the field's <see cref="StilFormField.Options"/>. The answer is the option's value.</summary>
    Choice,

    /// <summary>Any number of the field's <see cref="StilFormField.Options"/>. The answer is a list of their values.</summary>
    Choices,

    /// <summary>A box to check, such as "I accept the terms". The answer is true or false; when it is required, it must be true.</summary>
    Checkbox,

    /// <summary>A score from 1 to <see cref="StilFormField.Max"/> (5 when it is not set). The answer is a number.</summary>
    Rating,

    /// <summary>One or more files. The answer is a list of <see cref="StilFormFile"/>: about the files, not what is in them.</summary>
    File,

    /// <summary>A drawn or typed signature. The answer is a <see cref="StilSignature"/> as an object.</summary>
    Signature,
}

/// <summary>An option of a choice: the value an answer stores, and the text a user sees (the value when it is null).</summary>
public sealed record StilFormOption(string Value, string? Text = null)
{
    /// <summary>The text a user sees.</summary>
    [JsonIgnore]
    public string DisplayText => string.IsNullOrWhiteSpace(Text) ? Value : Text;
}

/// <summary>
/// A field of a form as data: its key in the answer, its type, its label and its rules. A rule
/// that is not for the field's type, such as a pattern on a number, is an error in the form
/// (<see cref="StilFormValidator.ValidateForm"/>), so no rule is skipped in silence.
/// </summary>
public sealed class StilFormField
{
    /// <summary>The name the answer is stored under, such as <c>email</c>. Each field of a form has its own.</summary>
    public string Key { get; set; } = "";

    public StilFormFieldType Type { get; set; }

    /// <summary>The question or label a user sees.</summary>
    public string Label { get; set; } = "";

    /// <summary>A line that helps fill it in.</summary>
    public string? Help { get; set; }

    /// <summary>A short example in the empty input.</summary>
    public string? Placeholder { get; set; }

    /// <summary>The field needs an answer. A checkbox must be checked.</summary>
    public bool Required { get; set; }

    /// <summary>
    /// The lowest value, as text in an invariant form: a number (<c>1.5</c>), a date
    /// (<c>2026-12-28</c>) or a time (<c>08:00</c>). For text it is the fewest characters, and for
    /// <see cref="StilFormFieldType.Choices"/> and <see cref="StilFormFieldType.File"/> the fewest
    /// options and files. An empty answer is a matter for <see cref="Required"/>.
    /// </summary>
    public string? Min { get; set; }

    /// <summary>
    /// The highest value, in the same form as <see cref="Min"/>: for text the most characters, for
    /// options and files the most of them (a file field takes one file when it is not set), and for
    /// a rating the highest score (5 when it is not set, and at most 10).
    /// </summary>
    public string? Max { get; set; }

    /// <summary>For a number: the most decimals, 0 for a whole number. Null for any number of decimals.</summary>
    public int? Decimals { get; set; }

    /// <summary>
    /// For text: a regular expression that the whole answer must match, such as <c>[A-Z]{3}[0-9]{3}</c>.
    /// It runs without backtracking, so no answer can make it slow; lookarounds and backreferences
    /// are therefore not supported.
    /// </summary>
    public string? Pattern { get; set; }

    /// <summary>What to tell a user whose answer does not match the <see cref="Pattern"/>, such as "Three letters and three digits".</summary>
    public string? PatternText { get; set; }

    /// <summary>The options of a <see cref="StilFormFieldType.Choice"/> or <see cref="StilFormFieldType.Choices"/>, in the order to show them.</summary>
    public List<StilFormOption> Options { get; set; } = [];

    /// <summary>For files: the types to accept, as in HTML, such as <c>.pdf,image/*</c>.</summary>
    public string? Accept { get; set; }

    /// <summary>For files: the largest size of each file, in bytes.</summary>
    public long? MaxFileSize { get; set; }

    /// <summary>
    /// When the field shows: a filter on the answers of fields before it. Null for always. The
    /// answer of a field that does not show is not required, not checked and not kept.
    /// </summary>
    public StilFilter? ShowWhen { get; set; }

    internal StilFormField Clone()
    {
        var copy = (StilFormField)MemberwiseClone();
        copy.Options = [.. Options];
        copy.ShowWhen = ShowWhen?.Clone();
        return copy;
    }
}

/// <summary>A group of fields under a heading. A section with a <see cref="Step"/> starts a new step.</summary>
public sealed class StilFormSection
{
    /// <summary>
    /// The title of the step that this section starts. The sections after it belong to the same
    /// step, until one that starts the next. Null in every section for a form without steps.
    /// </summary>
    public string? Step { get; set; }

    /// <summary>The heading.</summary>
    public string? Title { get; set; }

    /// <summary>A text under the heading.</summary>
    public string? Description { get; set; }

    /// <summary>When the section and its fields show: a filter on the answers of fields in earlier sections. Null for always.</summary>
    public StilFilter? ShowWhen { get; set; }

    public List<StilFormField> Fields { get; set; } = [];

    /// <summary>Adds a field and returns the section, to build forms in code.</summary>
    public StilFormSection Add(StilFormField field)
    {
        Fields.Add(field);
        return this;
    }

    internal StilFormSection Clone()
    {
        var copy = (StilFormSection)MemberwiseClone();
        copy.ShowWhen = ShowWhen?.Clone();
        copy.Fields = [.. Fields.Select(field => field.Clone())];
        return copy;
    }
}

/// <summary>A step of a form: its title and its sections. See <see cref="StilFormData.GetSteps"/>.</summary>
public sealed record StilFormStep(string Title, IReadOnlyList<StilFormSection> Sections);

/// <summary>
/// A form as data: sections of fields with their rules, and when each one shows. It can be saved as
/// JSON (<see cref="StilFormJson"/>) and changed without a new version of the app.
/// <see cref="StilFormValidator"/> checks an answer against it, on the server too.
/// </summary>
public sealed class StilFormData
{
    /// <summary>The version of the format; see <see cref="StilFormJson.CurrentVersion"/>.</summary>
    public int Version { get; set; } = StilFormJson.CurrentVersion;

    public string? Title { get; set; }

    /// <summary>A text under the title.</summary>
    public string? Description { get; set; }

    /// <summary>The language of the form's texts, such as <c>sv</c>, when it is not the page's.</summary>
    public string? Language { get; set; }

    public List<StilFormSection> Sections { get; set; } = [];

    /// <summary>Adds a section and returns the form, to build forms in code.</summary>
    public StilFormData Add(StilFormSection section)
    {
        Sections.Add(section);
        return this;
    }

    /// <summary>A copy that shares nothing with this form.</summary>
    public StilFormData Clone()
    {
        var copy = (StilFormData)MemberwiseClone();
        copy.Sections = [.. Sections.Select(section => section.Clone())];
        return copy;
    }

    /// <summary>Every field of the form, in order.</summary>
    public IEnumerable<StilFormField> GetFields() => Sections.SelectMany(section => section.Fields);

    /// <summary>The form's steps, or an empty list when no section starts one.</summary>
    public IReadOnlyList<StilFormStep> GetSteps()
    {
        if (!Sections.Any(section => StartsStep(section)))
        {
            return [];
        }

        var steps = new List<(string Title, List<StilFormSection> Sections)>();
        foreach (var section in Sections)
        {
            if (steps.Count == 0 || StartsStep(section))
            {
                steps.Add((section.Step ?? "", []));
            }

            steps[^1].Sections.Add(section);
        }

        return [.. steps.Select(step => new StilFormStep(step.Title, step.Sections))];
    }

    internal static bool StartsStep(StilFormSection section) => !string.IsNullOrWhiteSpace(section.Step);
}

/// <summary>The section that StilFormEditor's preview should show, by its place in the form. A new object each time it should go there.</summary>
internal sealed class StilFormPreview(int section)
{
    public int Section { get; } = section;
}
