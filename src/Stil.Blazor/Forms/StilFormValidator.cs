using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Stil.Blazor.Components;

/// <summary>What is wrong in a form.</summary>
public enum StilFormIssueKind
{
    /// <summary>A field has no key.</summary>
    MissingKey,

    /// <summary>Two fields have the same key.</summary>
    DuplicateKey,

    /// <summary>A field has no label.</summary>
    MissingLabel,

    /// <summary>A choice has no options, or options with no value or the same value.</summary>
    InvalidOptions,

    /// <summary>A limit is not of the field's kind, such as <c>abc</c> for a number, or the lowest is above the highest.</summary>
    InvalidLimit,

    /// <summary>The pattern is not a regular expression, or uses a part that is not supported.</summary>
    InvalidPattern,

    /// <summary>A rule that the field's type does not have, such as a pattern on a number.</summary>
    RuleNotForType,

    /// <summary>A condition looks at a field that is not before it, or compares it with something it cannot be.</summary>
    InvalidCondition,

    /// <summary>The form has steps, but its first section does not start one.</summary>
    MissingStep,
}

/// <summary>
/// Something wrong with a form: what kind, the key of the field it is about (null for a section),
/// and a message in English for logs and for whoever builds the form.
/// </summary>
public sealed record StilFormIssue(StilFormIssueKind Kind, string? Field, string Message);

/// <summary>A form that cannot be used, with everything that is wrong with it.</summary>
public sealed class StilFormException(IReadOnlyList<StilFormIssue> issues)
    : Exception(issues.Count == 1 ? issues[0].Message : $"The form has {issues.Count} problems. {issues[0].Message}")
{
    public IReadOnlyList<StilFormIssue> Issues { get; } = issues;
}

/// <summary>Which rule an answer breaks.</summary>
public enum StilFormErrorKind
{
    /// <summary>The field needs an answer.</summary>
    Required,

    /// <summary>The answer is not what the field asks for, such as text for a number or an option that does not exist.</summary>
    Invalid,

    /// <summary>Below <see cref="StilFormField.Min"/>.</summary>
    Minimum,

    /// <summary>Above <see cref="StilFormField.Max"/>.</summary>
    Maximum,

    /// <summary>More decimals than <see cref="StilFormField.Decimals"/>.</summary>
    Decimals,

    /// <summary>The text does not match <see cref="StilFormField.Pattern"/>.</summary>
    Pattern,

    /// <summary>A file is not of a type in <see cref="StilFormField.Accept"/>.</summary>
    FileType,

    /// <summary>A file is larger than <see cref="StilFormField.MaxFileSize"/>.</summary>
    FileSize,
}

/// <summary>An answer that breaks a rule: the key and label of its field, which rule, and a message for the user.</summary>
public sealed record StilFormError(string Field, string Label, StilFormErrorKind Kind, string Message);

/// <summary>
/// The result of checking an answer. <paramref name="Answers"/> has only the answers that belong
/// to the form: those of fields that show, of the right kind. Save these, not what the client sent.
/// </summary>
/// <param name="Answers">The answers to keep.</param>
/// <param name="Errors">What is wrong, in the order of the fields; at most one for each field.</param>
public sealed record StilFormResult(StilFormAnswers Answers, IReadOnlyList<StilFormError> Errors)
{
    /// <summary>True when the answer breaks no rule.</summary>
    public bool IsValid => Errors.Count == 0;
}

/// <summary>
/// Checks a form, and the answers to it. It needs no browser and no component, so an API runs the
/// same rules as the form on the page, and a client cannot get around them.
/// </summary>
public static class StilFormValidator
{
    private const int DefaultMaxRating = 5;
    private const int HighestMaxRating = 10;
    private const int MostDecimals = 10;

    private static readonly EmailAddressAttribute Email = new();

    /// <summary>What is wrong with the form itself; empty when it can be used. Check a form when it is saved.</summary>
    public static IReadOnlyList<StilFormIssue> ValidateForm(StilFormData form)
    {
        ArgumentNullException.ThrowIfNull(form);
        return [.. FindIssues(form).Select(found => found.Issue)];
    }

    /// <summary>What is wrong with the form, each with the field or section it is about, or the form.</summary>
    internal static IReadOnlyList<(StilFormIssue Issue, object Item)> FindIssues(StilFormData form)
    {
        var issues = new List<(StilFormIssue Issue, object Item)>();
        var all = form.GetFields().Select(field => field.Key).ToHashSet(StringComparer.Ordinal);
        var earlier = new Dictionary<string, StilFormField>(StringComparer.Ordinal);

        if (form.Sections.Count > 0 && !StilFormData.StartsStep(form.Sections[0]) && form.Sections.Any(StilFormData.StartsStep))
        {
            issues.Add((new(StilFormIssueKind.MissingStep, null, "The form has steps, so its first section must start one."), form.Sections[0]));
        }

        foreach (var section in form.Sections)
        {
            AddCondition(section.ShowWhen, null, section);
            foreach (var field in section.Fields)
            {
                if (string.IsNullOrWhiteSpace(field.Key))
                {
                    issues.Add((new(StilFormIssueKind.MissingKey, null, $"The field '{field.Label}' has no key."), field));
                }

                if (string.IsNullOrWhiteSpace(field.Label))
                {
                    issues.Add((new(StilFormIssueKind.MissingLabel, field.Key, $"The field '{field.Key}' has no label."), field));
                }

                issues.AddRange(RulesOf(field).Select(issue => (issue, (object)field)));
                AddCondition(field.ShowWhen, field.Key, field);
                if (!string.IsNullOrWhiteSpace(field.Key) && !earlier.TryAdd(field.Key, field))
                {
                    issues.Add((new(StilFormIssueKind.DuplicateKey, field.Key, $"Two fields have the key '{field.Key}'."), field));
                }
            }
        }

        return issues;

        void AddCondition(StilFilter? condition, string? field, object item)
        {
            if (condition is not null)
            {
                issues.AddRange(StilFormCondition.Validate(condition, earlier, all.Contains)
                    .Select(message => (new StilFormIssue(StilFormIssueKind.InvalidCondition, field, message), item)));
            }
        }
    }

    /// <summary>
    /// Checks the answers against the form's rules. A field that does not show is not required, and
    /// its answer is left out, as are answers to fields the form does not have. The messages are in
    /// the current UI culture, from <paramref name="localizer"/> when it is given and else Stil's own.
    /// About a file it can only check what the client says; check the file you receive too.
    /// Throws a <see cref="StilFormException"/> when the form itself is wrong.
    /// </summary>
    public static StilFormResult Validate(StilFormData form, StilFormAnswers answers, IStilLocalizer? localizer = null)
    {
        ArgumentNullException.ThrowIfNull(form);
        ArgumentNullException.ThrowIfNull(answers);
        if (ValidateForm(form) is { Count: > 0 } issues)
        {
            throw new StilFormException(issues);
        }

        return Check(form, answers, localizer ?? StilLocalizer.BuiltIn, CultureInfo.CurrentUICulture).Result;
    }

    /// <summary>The result of a check, with the sections and fields that show for the answers.</summary>
    internal sealed record Outcome(StilFormResult Result, IReadOnlySet<StilFormSection> Sections, IReadOnlySet<StilFormField> Fields);

    /// <summary>Checks the answers to a form that is known to be right, with the messages in a culture's language.</summary>
    internal static Outcome Check(StilFormData form, StilFormAnswers answers, IStilLocalizer localizer, CultureInfo culture)
    {
        var texts = new Texts(localizer, culture);
        var shownSections = new HashSet<StilFormSection>(ReferenceEqualityComparer.Instance);
        var shownFields = new HashSet<StilFormField>(ReferenceEqualityComparer.Instance);
        var fields = new Dictionary<string, StilFormField>(StringComparer.Ordinal);
        var values = new Dictionary<string, object>(StringComparer.Ordinal);
        var kept = new StilFormAnswers();
        var errors = new List<StilFormError>();

        // A condition only looks back, so one pass is enough. The answer of a hidden field is not in
        // the values, so a field that depends on it sees no answer.
        foreach (var section in form.Sections)
        {
            var sectionShows = StilFormCondition.Holds(section.ShowWhen, fields, values);
            if (sectionShows)
            {
                shownSections.Add(section);
            }

            foreach (var field in section.Fields)
            {
                var shows = sectionShows && StilFormCondition.Holds(field.ShowWhen, fields, values);
                fields.Add(field.Key, field);
                if (!shows)
                {
                    continue;
                }

                shownFields.Add(field);
                var node = answers.Values[field.Key];
                var value = Read(field, node);
                if (value is null)
                {
                    if (!IsBlank(field, node))
                    {
                        Add(field, StilFormErrorKind.Invalid, texts.Invalid(field));
                    }
                    else if (field.Required)
                    {
                        Add(field, StilFormErrorKind.Required, texts.Required(field));
                    }

                    continue;
                }

                values.Add(field.Key, value);
                kept.Set(field.Key, value);
                if (field.Required && value is false)
                {
                    Add(field, StilFormErrorKind.Required, texts.Required(field));
                }
                else if (Broken(field, value, texts) is { } broken)
                {
                    Add(field, broken.Kind, broken.Message);
                }
            }
        }

        return new Outcome(new StilFormResult(kept, errors), shownSections, shownFields);

        void Add(StilFormField field, StilFormErrorKind kind, string message) =>
            errors.Add(new StilFormError(field.Key, field.Label, kind, message));
    }

    /// <summary>The type of a field's limits: a whole number of something, a number, a date or a time.</summary>
    private static object? ParseLimit(StilFormFieldType type, string text) => type switch
    {
        StilFormFieldType.Number => StilFormAnswers.TryParseNumber(text, out var number) ? number : null,
        StilFormFieldType.Date => StilFormAnswers.TryParseDate(text, out var date) ? date : null,
        StilFormFieldType.Time => StilFormAnswers.TryParseTime(text, out var time) ? time : null,
        _ => int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var count) ? (decimal)count : null,
    };

    internal static bool IsText(StilFormFieldType type) =>
        type is StilFormFieldType.Text or StilFormFieldType.LongText or StilFormFieldType.Email;

    internal static bool IsChoice(StilFormFieldType type) => type is StilFormFieldType.Choice or StilFormFieldType.Choices;

    private static IEnumerable<StilFormIssue> RulesOf(StilFormField field)
    {
        StilFormIssue Issue(StilFormIssueKind kind, string message) => new(kind, field.Key, $"The field '{field.Key}' ({field.Type}) {message}");

        // Rules the type does not have.
        var hasLimits = field.Type is not (StilFormFieldType.Choice or StilFormFieldType.Checkbox or StilFormFieldType.Signature);
        (string Name, bool Set, bool Allowed)[] rules =
        [
            ("min", field.Min is not null, hasLimits && field.Type != StilFormFieldType.Rating),
            ("max", field.Max is not null, hasLimits),
            ("decimals", field.Decimals is not null, field.Type == StilFormFieldType.Number),
            ("pattern", field.Pattern is not null || field.PatternText is not null, IsText(field.Type)),
            ("options", field.Options.Count > 0, IsChoice(field.Type)),
            ("accept", field.Accept is not null, field.Type == StilFormFieldType.File),
            ("maxFileSize", field.MaxFileSize is not null, field.Type == StilFormFieldType.File),
        ];
        foreach (var rule in rules.Where(rule => rule is { Set: true, Allowed: false }))
        {
            yield return Issue(StilFormIssueKind.RuleNotForType, $"has the rule '{rule.Name}', which is not for its type.");
        }

        if (IsChoice(field.Type))
        {
            if (field.Options.Count == 0)
            {
                yield return Issue(StilFormIssueKind.InvalidOptions, "has no options.");
            }
            else if (field.Options.Any(option => string.IsNullOrWhiteSpace(option.Value)))
            {
                yield return Issue(StilFormIssueKind.InvalidOptions, "has an option with no value.");
            }
            else if (field.Options.GroupBy(option => option.Value, StringComparer.Ordinal).FirstOrDefault(same => same.Count() > 1) is { } twice)
            {
                yield return Issue(StilFormIssueKind.InvalidOptions, $"has the option '{twice.Key}' twice.");
            }
        }

        if (hasLimits)
        {
            var min = field.Min is null ? null : ParseLimit(field.Type, field.Min);
            var max = field.Max is null ? null : ParseLimit(field.Type, field.Max);
            foreach (var (text, limit) in new[] { (field.Min, min), (field.Max, max) })
            {
                if (text is not null && limit is null)
                {
                    yield return Issue(StilFormIssueKind.InvalidLimit, $"has the limit '{text}', which it cannot be compared with.");
                }
            }

            if (min is not null && max is not null && ((IComparable)min).CompareTo(max) > 0)
            {
                yield return Issue(StilFormIssueKind.InvalidLimit, $"has a lowest value, {field.Min}, above its highest, {field.Max}.");
            }

            if (field.Type is StilFormFieldType.Rating or StilFormFieldType.File && max is 0m)
            {
                yield return Issue(StilFormIssueKind.InvalidLimit, "must have a highest value of 1 or more.");
            }

            if (field.Type == StilFormFieldType.Rating && max is > (decimal)HighestMaxRating)
            {
                yield return Issue(StilFormIssueKind.InvalidLimit, $"can have a highest score of {HighestMaxRating}, not {field.Max}.");
            }

            // One file is the most when no other limit is set.
            if (field.Type == StilFormFieldType.File && field.Max is null && min is > 1m)
            {
                yield return Issue(StilFormIssueKind.InvalidLimit, "takes one file unless it has a 'max', so its 'min' cannot be higher.");
            }
        }

        if (field.Decimals is < 0 or > MostDecimals)
        {
            yield return Issue(StilFormIssueKind.InvalidLimit, $"can have 0 to {MostDecimals} decimals, not {field.Decimals}.");
        }

        if (field.MaxFileSize is <= 0)
        {
            yield return Issue(StilFormIssueKind.InvalidLimit, "must have a largest file size of 1 byte or more.");
        }

        if (field.Pattern is not null && IsText(field.Type) && PatternError(field.Pattern) is { } error)
        {
            yield return Issue(StilFormIssueKind.InvalidPattern, $"has a pattern that cannot be used: {error}");
        }
    }

    private static string? PatternError(string pattern)
    {
        try
        {
            // By itself first: "a)(b" is only valid inside the group that WholeAnswer puts around it.
            _ = new Regex(pattern, RegexOptions.NonBacktracking);
            _ = WholeAnswer(pattern);
            return null;
        }
        catch (Exception error) when (error is ArgumentException or NotSupportedException)
        {
            return error.Message;
        }
    }

    private static Regex WholeAnswer(string pattern) =>
        new($@"\A(?:{pattern})\z", RegexOptions.NonBacktracking | RegexOptions.CultureInvariant);

    // No answer at all, as opposed to one of the wrong kind.
    private static bool IsBlank(StilFormField field, JsonNode? node) => node switch
    {
        null => true,
        JsonArray { Count: 0 } => field.Type is StilFormFieldType.Choices or StilFormFieldType.File,
        _ when StilFormAnswers.TextOf(node) is { } text => string.IsNullOrWhiteSpace(text),
        _ => field.Type == StilFormFieldType.Rating && StilFormAnswers.NumberOf(node) is 0m,
    };

    // The answer as the kind of value its type has, or null when it is empty or of another kind.
    private static object? Read(StilFormField field, JsonNode? node)
    {
        switch (field.Type)
        {
            case StilFormFieldType.Number:
                return StilFormAnswers.NumberOf(node);
            case StilFormFieldType.Rating:
                return StilFormAnswers.NumberOf(node) is { } score && score >= 1 && score <= HighestScore(field) && score == decimal.Truncate(score)
                    ? decimal.Truncate(score)
                    : null;
            case StilFormFieldType.Date:
                return StilFormAnswers.TryParseDate(StilFormAnswers.TextOf(node), out var date) ? date : null;
            case StilFormFieldType.Time:
                return StilFormAnswers.TryParseTime(StilFormAnswers.TextOf(node), out var time) ? time : null;
            case StilFormFieldType.Checkbox:
                return StilFormAnswers.KindOf(node) switch { JsonValueKind.True => true, JsonValueKind.False => false, _ => null };
            case StilFormFieldType.Choice:
                return StilFormAnswers.TextOf(node) is { } choice && field.Options.Any(option => option.Value == choice) ? choice : null;
            case StilFormFieldType.Choices:
                var chosen = StilFormAnswers.TryReadList(node, StilFormAnswers.TextOf);
                return chosen is { Count: > 0 } && chosen.All(value => field.Options.Any(option => option.Value == value))
                    // In the order of the form, each once.
                    ? field.Options.Select(option => option.Value).Where(chosen.Contains).ToList()
                    : null;
            case StilFormFieldType.File:
                return StilFormAnswers.TryReadList(node, StilFormAnswers.FileOf) is { Count: > 0 } files ? files : null;
            case StilFormFieldType.Signature:
                return StilFormAnswers.SignatureOf(node);
            default:
                return StilFormAnswers.TextOf(node) is { } text && !string.IsNullOrWhiteSpace(text) ? text : null;
        }
    }

    internal static int HighestScore(StilFormField field) => MaxOr(field, DefaultMaxRating);

    internal static int MostFiles(StilFormField field) => MaxOr(field, 1);

    private static int MaxOr(StilFormField field, int other) =>
        field.Max is { } max && ParseLimit(field.Type, max) is decimal count ? (int)count : other;

    // The first rule the answer breaks.
    private static (StilFormErrorKind Kind, string Message)? Broken(StilFormField field, object value, Texts texts)
    {
        // A rating outside its scale is not a value of it, so Read has already refused it.
        var measure = field.Type switch
        {
            StilFormFieldType.Number or StilFormFieldType.Date or StilFormFieldType.Time => value,
            StilFormFieldType.Choices => (decimal)((IReadOnlyList<string>)value).Count,
            StilFormFieldType.File => (decimal)((IReadOnlyList<StilFormFile>)value).Count,
            _ when IsText(field.Type) => (decimal)((string)value).Length,
            _ => null,
        };

        if (field.Type == StilFormFieldType.Email && !IsEmail((string)value))
        {
            return (StilFormErrorKind.Invalid, texts.Invalid(field));
        }

        if (measure is IComparable comparable)
        {
            if (field.Min is not null && ParseLimit(field.Type, field.Min) is { } min && comparable.CompareTo(min) < 0)
            {
                return (StilFormErrorKind.Minimum, texts.Limit(field, min, lowest: true));
            }

            var max = field.Max is not null ? ParseLimit(field.Type, field.Max) : field.Type == StilFormFieldType.File ? 1m : null;
            if (max is not null && comparable.CompareTo(max) > 0)
            {
                return (StilFormErrorKind.Maximum, texts.Limit(field, max, lowest: false));
            }
        }

        if (field.Decimals is { } decimals && value is decimal number && decimal.Round(number, decimals) != number)
        {
            return (StilFormErrorKind.Decimals, texts.Decimals(decimals));
        }

        if (field.Pattern is { } pattern && !WholeAnswer(pattern).IsMatch((string)value))
        {
            return (StilFormErrorKind.Pattern, string.IsNullOrWhiteSpace(field.PatternText) ? texts.Get("Form.Pattern") : field.PatternText);
        }

        foreach (var file in value as IReadOnlyList<StilFormFile> ?? [])
        {
            if (!StilFileUpload.IsAccepted(field.Accept, file.Name, file.ContentType))
            {
                return (StilFormErrorKind.FileType, texts.Format("FileUpload.WrongTypeFormat", file.Name));
            }

            if (field.MaxFileSize is { } size && file.Size > size)
            {
                return (StilFormErrorKind.FileSize, texts.Format("FileUpload.TooLargeFormat", file.Name, StilFileUpload.FormatSize(size)));
            }
        }

        return null;
    }

    private static bool IsEmail(string text) => Email.IsValid(text) && !text.Any(char.IsWhiteSpace);

    private sealed class Texts(IStilLocalizer localizer, CultureInfo culture)
    {
        public string Get(string key) => StilLocalizer.Get(localizer, key, culture);

        public string Format(string key, params object[] values) => string.Format(CultureInfo.CurrentCulture, Get(key), values);

        public string Required(StilFormField field) => Get(field.Type switch
        {
            StilFormFieldType.Choice or StilFormFieldType.Rating => "Form.RequiredChoice",
            StilFormFieldType.Choices => "Form.RequiredChoices",
            StilFormFieldType.Checkbox => "Form.RequiredCheckbox",
            StilFormFieldType.File => "Form.RequiredFile",
            StilFormFieldType.Signature => "Form.RequiredSignature",
            _ => "Form.Required",
        });

        public string Invalid(StilFormField field) => Get(field.Type switch
        {
            StilFormFieldType.Number => "Form.InvalidNumber",
            StilFormFieldType.Date => "Form.InvalidDate",
            StilFormFieldType.Time => "Form.InvalidTime",
            StilFormFieldType.Email => "Form.InvalidEmail",
            StilFormFieldType.Choice or StilFormFieldType.Choices or StilFormFieldType.Rating => "Form.InvalidOption",
            _ => "Form.Invalid",
        });

        public string Decimals(int decimals) => decimals == 0 ? Get("Form.WholeNumber") : Format("Form.DecimalsFormat", decimals);

        public string Limit(StilFormField field, object limit, bool lowest)
        {
            var text = limit switch
            {
                DateOnly date => date.ToString("d", CultureInfo.CurrentCulture),
                TimeOnly time => time.ToString("t", CultureInfo.CurrentCulture),
                _ => ((decimal)limit).ToString("#,0.##########", CultureInfo.CurrentCulture),
            };
            return Format(field.Type switch
            {
                StilFormFieldType.Number => lowest ? "Form.MinimumFormat" : "Form.MaximumFormat",
                StilFormFieldType.Date or StilFormFieldType.Time => lowest ? "Form.EarliestFormat" : "Form.LatestFormat",
                StilFormFieldType.Choices => lowest ? "Form.MinimumChoicesFormat" : "Form.MaximumChoicesFormat",
                StilFormFieldType.File => lowest ? "Form.MinimumFilesFormat" : "Form.MaximumFilesFormat",
                _ => lowest ? "Form.MinimumLengthFormat" : "Form.MaximumLengthFormat",
            }, text);
        }
    }
}
