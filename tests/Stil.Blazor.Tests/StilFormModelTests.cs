using System.Globalization;
using System.Text.Json;
using Stil.Blazor.Components;
using Op = Stil.Blazor.Components.StilFilterOperator;
using Type = Stil.Blazor.Components.StilFormFieldType;

namespace Stil.Blazor.Tests;

public class StilFormModelTests
{
    // One field of each type, in two steps, with a condition on a field and one on a section.
    private const string DamageReport = """
        {
          "version": 1,
          "title": "Damage report",
          "language": "en",
          "sections": [
            {
              "step": "What happened",
              "title": "The damage",
              "fields": [
                { "key": "title", "type": "text", "label": "What is damaged?", "required": true, "min": 3, "max": 40 },
                { "key": "details", "type": "longText", "label": "Details", "help": "As much as you know." },
                { "key": "cost", "type": "number", "label": "Cost", "min": 0, "max": 5000.5, "decimals": 2 },
                { "key": "day", "type": "date", "label": "Day", "required": true, "min": "2026-01-01", "max": "2026-12-31" },
                { "key": "time", "type": "time", "label": "Time", "min": "06:00" },
                { "key": "kind", "type": "choice", "label": "Kind", "required": true,
                  "options": [ "Scratch", { "value": "dent", "text": "A dent" }, { "value": "other", "text": "Something else" } ] },
                { "key": "otherKind", "type": "text", "label": "What kind?", "required": true,
                  "showWhen": { "rules": [ { "field": "kind", "operator": "is", "value": "other" } ] } },
                { "key": "places", "type": "choices", "label": "Where?", "options": [ "Front", "Side", "Back" ], "max": 2 }
              ]
            },
            {
              "step": "You",
              "fields": [
                { "key": "email", "type": "email", "label": "E-mail" },
                { "key": "plate", "type": "text", "label": "Plate", "pattern": "[A-Z]{3}[0-9]{3}", "patternText": "Three letters and three digits." },
                { "key": "photos", "type": "file", "label": "Photos", "accept": ".jpg,image/png", "max": 3, "maxFileSize": 1048576 },
                { "key": "score", "type": "rating", "label": "How did we do?" },
                { "key": "insured", "type": "checkbox", "label": "The van is insured" }
              ]
            },
            {
              "title": "Insurance",
              "showWhen": { "rules": [ { "field": "insured", "operator": "is", "value": true } ] },
              "fields": [
                { "key": "accept", "type": "checkbox", "label": "Send it to the insurance company", "required": true },
                { "key": "signature", "type": "signature", "label": "Signature", "required": true }
              ]
            }
          ]
        }
        """;

    private static StilFormData Report() => StilFormJson.Deserialize(DamageReport);

    private static StilFormAnswers GoodAnswers() => new StilFormAnswers()
        .Set("title", "The left door")
        .Set("cost", 1200.5m)
        .Set("day", new DateOnly(2026, 12, 20))
        .Set("time", new TimeOnly(14, 30))
        .Set("kind", "dent")
        .Set("places", new[] { "Side" })
        .Set("email", "maja@example.com")
        .Set("plate", "ABC123")
        .Set("photos", new[] { new StilFormFile("door.JPG", 1000, "image/jpeg", "files/17") })
        .Set("score", 4)
        .Set("insured", true)
        .Set("accept", true)
        .Set("signature", StilSignature.Typed("Maja Lind"));

    private static StilFormData Form(params StilFormField[] fields)
    {
        var section = new StilFormSection();
        section.Fields.AddRange(fields);
        foreach (var field in fields.Where(field => field.Label.Length == 0))
        {
            field.Label = field.Key;
        }

        return new StilFormData().Add(section);
    }

    private static StilFilter When(string field, Op op, string? value = null, string? value2 = null, params string[] values) =>
        new() { Rules = [new() { Field = field, Operator = op, Value = value, Value2 = value2, Values = [.. values] }] };

    private static StilFormResult Check(StilFormField field, string answer)
    {
        field.Key = "x";
        return StilFormValidator.Validate(Form(field), StilFormJson.DeserializeAnswers($$"""{ "x": {{answer}} }"""));
    }

    private static void InCulture(string culture, Action test)
    {
        var (previous, previousUi) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
        try
        {
            test();
        }
        finally
        {
            (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = (previous, previousUi);
        }
    }

    // ---- JSON

    [Fact]
    public void AFormReadsFromJson()
    {
        var form = Report();

        Assert.Empty(StilFormValidator.ValidateForm(form));
        Assert.Equal("Damage report", form.Title);
        Assert.Equal(15, form.GetFields().Count());
        Assert.Equal(Enum.GetValues<Type>().Order(), form.GetFields().Select(field => field.Type).Distinct().Order());
        var cost = form.GetFields().Single(field => field.Key == "cost");
        Assert.Equal(("0", "5000.5", 2), (cost.Min, cost.Max, cost.Decimals));
        var kind = form.GetFields().Single(field => field.Key == "kind");
        Assert.Equal(["Scratch", "A dent", "Something else"], kind.Options.Select(option => option.DisplayText));
        Assert.Equal("true", form.Sections[2].ShowWhen!.Rules[0].Value);
    }

    [Fact]
    public void AFormRoundTripsAndLeavesOutWhatIsEmpty()
    {
        var json = StilFormJson.Serialize(Report());

        Assert.Equal(json, StilFormJson.Serialize(StilFormJson.Deserialize(json)));
        Assert.Equal(
            """{"version":1,"title":"Fråga <b>","sections":[{"fields":[{"key":"size","type":"choice","label":"Size","options":["S",{"value":"m","text":"Medium"}],"showWhen":{"logic":"and","rules":[{"field":"a","operator":"isOneOf","values":["x"]}]}}]}]}"""
                .Replace("<b>", "\\u003Cb\\u003E"),
            StilFormJson.Serialize(
                new StilFormData { Title = "Fråga <b>" }.Add(new StilFormSection().Add(new()
                {
                    Key = "size", Type = Type.Choice, Label = "Size", Options = [new("S"), new("m", "Medium")],
                    ShowWhen = When("a", Op.IsOneOf, values: "x"),
                })), indented: false));
    }

    [Theory]
    [InlineData("null", "not a form")]
    [InlineData("""{ "version": 2, "sections": [] }""", "version 2")]
    [InlineData("""{ "version": 2, "somethingNew": true }""", "version 2")]
    [InlineData("""{ "sections": [ { "fields": [ { "key": "a", "requried": true } ] } ] }""", "requried")]
    [InlineData("""{ "sections": [ { "fields": [ { "key": "a", "type": "telepathy" } ] } ] }""", "type")]
    [InlineData("""{ "sections": [ { "fields": [ { "key": "a", "type": 3 } ] } ] }""", "type")]
    [InlineData("""{ "sections": [ { "fields": [ { "key": "a", "required": true, "required": false } ] } ] }""", "required")]
    [InlineData("""{ "sections": [ { "fields": [ { "options": [ { "value": "a", "color": "red" } ] } ] } ] }""", "color")]
    [InlineData("""{ "sections": [ { "fields": [ { "options": [ 3 ] } ] } ] }""", "option")]
    [InlineData("""{ "sections": [ { "fields": [ { "min": [1] } ] } ] }""", "text, a number")]
    public void JsonThatIsNotAFormIsRefused(string json, string message)
    {
        var error = Assert.Throws<JsonException>(() => StilFormJson.Deserialize(json));
        Assert.Contains(message, error.Message);
    }

    [Fact]
    public void NullListsAndCommentsAreRead()
    {
        var form = StilFormJson.Deserialize("""
            {
              // A comment
              "sections": [ null, { "fields": null }, { "fields": [ { "key": "a", "label": null, "options": null, "showWhen": { "rules": null } }, ] } ],
            }
            """);

        Assert.Equal(2, form.Sections.Count);
        Assert.Equal("", Assert.Single(form.GetFields()).Label);
        Assert.Equal(StilFormIssueKind.MissingLabel, Assert.Single(StilFormValidator.ValidateForm(form)).Kind);
    }

    [Fact]
    public void AnswersRoundTripThroughJson()
    {
        var drawn = new StilSignature([[new(1.234, 2, 0.5), new(3, 4, 1)], [new(5, 6, 0.5)]], null, 400, 120);
        var answers = StilFormJson.DeserializeAnswers(StilFormJson.SerializeAnswers(GoodAnswers().Set("drawn", drawn).Set("half", 0.5)));

        Assert.Equal("The left door", answers.GetText("title"));
        Assert.Equal(1200.5m, answers.GetNumber("cost"));
        Assert.Equal(0.5m, answers.GetNumber("half"));
        Assert.Equal(new DateOnly(2026, 12, 20), answers.GetDate("day"));
        Assert.Equal(new TimeOnly(14, 30), answers.GetTime("time"));
        Assert.Equal(["Side"], answers.GetList("places"));
        Assert.Equal(new StilFormFile("door.JPG", 1000, "image/jpeg", "files/17"), Assert.Single(answers.GetFiles("photos")));
        Assert.True(answers.GetBool("insured"));
        Assert.Equal("Maja Lind", answers.GetSignature("signature")!.TypedName);
        var signature = answers.GetSignature("drawn")!;
        Assert.Equal((400d, 120d, 2), (signature.Width, signature.Height, signature.Strokes.Count));
        Assert.Equal(new StilSignaturePoint(1.23, 2, 0.5), signature.Strokes[0][0]);

        Assert.Null(answers.GetText("missing"));
        Assert.Null(answers.GetNumber("title"));
        Assert.Null(answers.GetDate("title"));
        Assert.Empty(answers.GetList("title"));
        Assert.Empty(answers.GetFiles("places"));
        Assert.Null(answers.GetSignature("photos"));
        Assert.False(answers.Set("title", null).Values.ContainsKey("title"));
        Assert.Throws<ArgumentException>(() => answers.Set("title", new object()));
    }

    [Theory]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("{")]
    [InlineData("""{ "a": 1, "a": 2 }""")]
    public void JsonThatIsNotAnswersIsRefused(string json) =>
        Assert.ThrowsAny<JsonException>(() => StilFormJson.DeserializeAnswers(json));

    // ---- Steps

    [Fact]
    public void SectionsAreGroupedIntoSteps()
    {
        var steps = Report().GetSteps();

        Assert.Equal(["What happened", "You"], steps.Select(step => step.Title));
        Assert.Equal([1, 2], steps.Select(step => step.Sections.Count));
        Assert.Empty(Form(new StilFormField { Key = "a" }).GetSteps());
    }

    [Fact]
    public void AFormWithStepsMustStartWithOne()
    {
        var form = new StilFormData().Add(new()).Add(new() { Step = "Two" });

        Assert.Equal(StilFormIssueKind.MissingStep, Assert.Single(StilFormValidator.ValidateForm(form)).Kind);
    }

    // ---- What is wrong with a form

    [Theory]
    [InlineData("""{ "type": "text" }""", StilFormIssueKind.MissingKey)]
    [InlineData("""{ "key": "first" }""", StilFormIssueKind.DuplicateKey)]
    [InlineData("""{ "key": "a", "type": "choice" }""", StilFormIssueKind.InvalidOptions)]
    [InlineData("""{ "key": "a", "type": "choice", "options": ["x", "x"] }""", StilFormIssueKind.InvalidOptions)]
    [InlineData("""{ "key": "a", "type": "choices", "options": ["x", " "] }""", StilFormIssueKind.InvalidOptions)]
    [InlineData("""{ "key": "a", "type": "number", "min": "abc" }""", StilFormIssueKind.InvalidLimit)]
    [InlineData("""{ "key": "a", "type": "number", "min": 5, "max": 4 }""", StilFormIssueKind.InvalidLimit)]
    [InlineData("""{ "key": "a", "type": "number", "decimals": -1 }""", StilFormIssueKind.InvalidLimit)]
    [InlineData("""{ "key": "a", "type": "date", "max": "31/12/2026" }""", StilFormIssueKind.InvalidLimit)]
    [InlineData("""{ "key": "a", "type": "date", "min": "2026-12-31", "max": "2026-01-01" }""", StilFormIssueKind.InvalidLimit)]
    [InlineData("""{ "key": "a", "type": "text", "max": 2.5 }""", StilFormIssueKind.InvalidLimit)]
    [InlineData("""{ "key": "a", "type": "rating", "max": 0 }""", StilFormIssueKind.InvalidLimit)]
    [InlineData("""{ "key": "a", "type": "rating", "max": 11 }""", StilFormIssueKind.InvalidLimit)]
    [InlineData("""{ "key": "a", "type": "file", "min": 2 }""", StilFormIssueKind.InvalidLimit)]
    [InlineData("""{ "key": "a", "type": "file", "maxFileSize": 0 }""", StilFormIssueKind.InvalidLimit)]
    [InlineData("""{ "key": "a", "pattern": "[a-z" }""", StilFormIssueKind.InvalidPattern)]
    [InlineData("""{ "key": "a", "pattern": "a)(b" }""", StilFormIssueKind.InvalidPattern)]
    [InlineData("""{ "key": "a", "pattern": "(?=x)y" }""", StilFormIssueKind.InvalidPattern)]
    [InlineData("""{ "key": "a", "type": "number", "pattern": "[0-9]" }""", StilFormIssueKind.RuleNotForType)]
    [InlineData("""{ "key": "a", "type": "text", "options": ["x"] }""", StilFormIssueKind.RuleNotForType)]
    [InlineData("""{ "key": "a", "type": "checkbox", "max": 1 }""", StilFormIssueKind.RuleNotForType)]
    [InlineData("""{ "key": "a", "type": "text", "decimals": 1 }""", StilFormIssueKind.RuleNotForType)]
    [InlineData("""{ "key": "a", "type": "signature", "accept": ".pdf" }""", StilFormIssueKind.RuleNotForType)]
    [InlineData("""{ "key": "a", "showWhen": { "rules": [ { "field": "nope", "operator": "isEmpty" } ] } }""", StilFormIssueKind.InvalidCondition)]
    [InlineData("""{ "key": "a", "showWhen": { "rules": [ { "field": "a", "operator": "isEmpty" } ] } }""", StilFormIssueKind.InvalidCondition)]
    [InlineData("""{ "key": "a", "showWhen": { "rules": [ { "field": "last", "operator": "isEmpty" } ] } }""", StilFormIssueKind.InvalidCondition)]
    [InlineData("""{ "key": "a", "showWhen": { "rules": [ { "field": "first", "operator": "contains", "value": "1" } ] } }""", StilFormIssueKind.InvalidCondition)]
    [InlineData("""{ "key": "a", "showWhen": { "rules": [ { "field": "first", "operator": "is", "value": "one" } ] } }""", StilFormIssueKind.InvalidCondition)]
    [InlineData("""{ "key": "a", "showWhen": { "rules": [ { "field": "first", "operator": "is" } ] } }""", StilFormIssueKind.InvalidCondition)]
    [InlineData("""{ "key": "a", "showWhen": { "groups": [ { "rules": [ { "field": "", "operator": "is", "value": 1 } ] } ] } }""", StilFormIssueKind.InvalidCondition)]
    public void AMistakeInAFormIsFound(string field, StilFormIssueKind kind)
    {
        var form = StilFormJson.Deserialize($$"""
            { "sections": [ { "fields": [ { "key": "first", "type": "number", "label": "First" }, {{field}}, { "key": "last", "label": "Last" } ] } ] }
            """);
        form.Sections[0].Fields[1].Label = "The field";

        Assert.Equal(kind, Assert.Single(StilFormValidator.ValidateForm(form)).Kind);
        var error = Assert.Throws<StilFormException>(() => StilFormValidator.Validate(form, new()));
        Assert.Equal(kind, Assert.Single(error.Issues).Kind);
    }

    // ---- Answers

    [Fact]
    public void GoodAnswersAreKept()
    {
        var result = StilFormValidator.Validate(Report(), GoodAnswers());

        Assert.Empty(result.Errors);
        Assert.True(result.IsValid);
        Assert.Equal(13, result.Answers.Values.Count);
        Assert.Equal("ABC123", result.Answers.GetText("plate"));
        // What is kept passes again, unchanged.
        Assert.Equal(StilFormJson.SerializeAnswers(result.Answers), StilFormJson.SerializeAnswers(StilFormValidator.Validate(Report(), result.Answers).Answers));
    }

    [Fact]
    public void NoAnswersMissesOnlyTheRequiredFieldsThatShow()
    {
        var result = StilFormValidator.Validate(Report(), new());

        Assert.Equal(["title", "day", "kind"], result.Errors.Select(error => error.Field));
        Assert.All(result.Errors, error => Assert.Equal(StilFormErrorKind.Required, error.Kind));
        Assert.Equal("What is damaged?", result.Errors[0].Label);
        Assert.Empty(result.Answers.Values);
    }

    [Fact]
    public void AHiddenFieldIsNotRequiredAndItsAnswerIsNotKept()
    {
        var answers = GoodAnswers().Set("otherKind", "Rust").Set("insured", false).Set("signature", null).Set("role", "admin");

        var result = StilFormValidator.Validate(Report(), answers);
        Assert.True(result.IsValid);
        Assert.False(result.Answers.Values.ContainsKey("otherKind"));
        Assert.False(result.Answers.Values.ContainsKey("accept"));
        Assert.False(result.Answers.Values.ContainsKey("role"));
        Assert.True(answers.Values.ContainsKey("role"));

        var shown = StilFormValidator.Validate(Report(), GoodAnswers().Set("kind", "other").Set("signature", null).Set("accept", false));
        Assert.Equal(["otherKind", "accept", "signature"], shown.Errors.Select(error => error.Field));
    }

    [Fact]
    public void AFieldThatDependsOnAHiddenFieldSeesNoAnswer()
    {
        var form = Form(
            new() { Key = "a", Type = Type.Checkbox },
            new() { Key = "b", ShowWhen = When("a", Op.Is, "true") },
            new() { Key = "c", Required = true, ShowWhen = When("b", Op.Is, "yes") });

        Assert.Equal("c", Assert.Single(StilFormValidator.Validate(form, new StilFormAnswers().Set("a", true).Set("b", "yes")).Errors).Field);
        Assert.True(StilFormValidator.Validate(form, new StilFormAnswers().Set("a", false).Set("b", "yes")).IsValid);
        // An answer of the wrong kind counts as none, too.
        Assert.Equal(["b"], StilFormValidator.Validate(form, new StilFormAnswers().Set("a", true).Set("b", 5)).Errors.Select(error => error.Field));
    }

    [Theory]
    [InlineData("text", "", "5", StilFormErrorKind.Invalid)]
    [InlineData("text", "", "{}", StilFormErrorKind.Invalid)]
    [InlineData("text", ", \"required\": true", "\"  \"", StilFormErrorKind.Required)]
    [InlineData("text", ", \"required\": true", "null", StilFormErrorKind.Required)]
    [InlineData("text", ", \"min\": 3", "\"ab\"", StilFormErrorKind.Minimum)]
    [InlineData("text", ", \"min\": 3", "\"\"", null)]
    [InlineData("text", ", \"max\": 3", "\"abcd\"", StilFormErrorKind.Maximum)]
    [InlineData("text", ", \"max\": 3", "\"abc\"", null)]
    [InlineData("text", ", \"pattern\": \"[a-z]+|[0-9]+\"", "\"abc\"", null)]
    [InlineData("text", ", \"pattern\": \"[a-z]+|[0-9]+\"", "\"abc1\"", StilFormErrorKind.Pattern)]
    [InlineData("text", ", \"pattern\": \"[a-z]+\"", "\"abc\\n\"", StilFormErrorKind.Pattern)]
    [InlineData("email", "", "\"maja@example.com\"", null)]
    [InlineData("email", "", "\"maja\"", StilFormErrorKind.Invalid)]
    [InlineData("email", "", "\"maja @example.com\"", StilFormErrorKind.Invalid)]
    [InlineData("number", "", "\"5\"", StilFormErrorKind.Invalid)]
    [InlineData("number", "", "1e400", StilFormErrorKind.Invalid)]
    [InlineData("number", ", \"required\": true", "0", null)]
    [InlineData("number", ", \"min\": 1.5", "1.4", StilFormErrorKind.Minimum)]
    [InlineData("number", ", \"max\": -1", "0", StilFormErrorKind.Maximum)]
    [InlineData("number", ", \"decimals\": 0", "2.0", null)]
    [InlineData("number", ", \"decimals\": 0", "2.5", StilFormErrorKind.Decimals)]
    [InlineData("date", "", "\"2026-02-30\"", StilFormErrorKind.Invalid)]
    [InlineData("date", ", \"min\": \"2026-02-10\"", "\"2026-02-09\"", StilFormErrorKind.Minimum)]
    [InlineData("date", ", \"max\": \"2026-02-10\"", "\"2026-02-10\"", null)]
    [InlineData("time", "", "\"25:00\"", StilFormErrorKind.Invalid)]
    [InlineData("time", ", \"max\": \"17:00\"", "\"17:00:01\"", StilFormErrorKind.Maximum)]
    [InlineData("choice", ", \"options\": [\"a\", \"b\"]", "\"b\"", null)]
    [InlineData("choice", ", \"options\": [\"a\", \"b\"]", "\"B\"", StilFormErrorKind.Invalid)]
    [InlineData("choice", ", \"options\": [\"a\", \"b\"]", "[\"a\"]", StilFormErrorKind.Invalid)]
    [InlineData("choices", ", \"options\": [\"a\", \"b\"]", "[\"a\", \"c\"]", StilFormErrorKind.Invalid)]
    [InlineData("choices", ", \"options\": [\"a\", \"b\"]", "\"a\"", StilFormErrorKind.Invalid)]
    [InlineData("choices", ", \"options\": [\"a\", \"b\"], \"required\": true", "[]", StilFormErrorKind.Required)]
    [InlineData("choices", ", \"options\": [\"a\", \"b\"], \"min\": 2", "[\"a\", \"a\"]", StilFormErrorKind.Minimum)]
    [InlineData("choices", ", \"options\": [\"a\", \"b\"], \"max\": 1", "[\"a\", \"b\"]", StilFormErrorKind.Maximum)]
    [InlineData("checkbox", ", \"required\": true", "false", StilFormErrorKind.Required)]
    [InlineData("checkbox", "", "\"true\"", StilFormErrorKind.Invalid)]
    [InlineData("rating", "", "5", null)]
    [InlineData("rating", "", "6", StilFormErrorKind.Invalid)]
    [InlineData("rating", "", "2.5", StilFormErrorKind.Invalid)]
    [InlineData("rating", ", \"max\": 10", "10", null)]
    [InlineData("rating", ", \"required\": true", "0", StilFormErrorKind.Required)]
    [InlineData("file", "", "[{ \"name\": \"a.pdf\", \"size\": 5 }]", null)]
    [InlineData("file", "", "[{ \"name\": \"a.pdf\" }]", StilFormErrorKind.Invalid)]
    [InlineData("file", "", "[{ \"name\": \"a.pdf\", \"size\": -5 }]", StilFormErrorKind.Invalid)]
    [InlineData("file", "", "[{ \"name\": \"a\", \"size\": 5 }, { \"name\": \"b\", \"size\": 5 }]", StilFormErrorKind.Maximum)]
    [InlineData("file", ", \"accept\": \".pdf\"", "[{ \"name\": \"a.exe\", \"size\": 5 }]", StilFormErrorKind.FileType)]
    [InlineData("file", ", \"maxFileSize\": 4", "[{ \"name\": \"a.pdf\", \"size\": 5 }]", StilFormErrorKind.FileSize)]
    [InlineData("signature", "", "{ \"typedName\": \"Maja\" }", null)]
    [InlineData("signature", "", "{ \"typedName\": \" \" }", StilFormErrorKind.Invalid)]
    [InlineData("signature", "", "{ \"strokes\": [[1, 2]] }", StilFormErrorKind.Invalid)]
    [InlineData("signature", "", "{ \"width\": 0, \"height\": 5, \"strokes\": [[1, 2, 0.5]] }", StilFormErrorKind.Invalid)]
    [InlineData("signature", ", \"required\": true", "null", StilFormErrorKind.Required)]
    public void EachRuleIsChecked(string type, string rules, string answer, StilFormErrorKind? kind)
    {
        var form = StilFormJson.Deserialize($$"""{ "sections": [ { "fields": [ { "key": "x", "type": "{{type}}", "label": "X"{{rules}} } ] } ] }""");

        var errors = StilFormValidator.Validate(form, StilFormJson.DeserializeAnswers($$"""{ "x": {{answer}} }""")).Errors;
        Assert.Equal(kind, errors.Count == 0 ? null : Assert.Single(errors).Kind);
    }

    [Fact]
    public void ChosenOptionsAreKeptOnceInTheOrderOfTheForm()
    {
        var result = Check(new() { Type = Type.Choices, Options = [new("a"), new("b"), new("c")] }, """["c", "a", "c"]""");

        Assert.Equal(["a", "c"], result.Answers.GetList("x"));
    }

    [Fact]
    public async Task APatternCannotMakeTheServerSlow()
    {
        var form = Form(new StilFormField { Key = "x", Pattern = "(a+)+b" });
        var answers = new StilFormAnswers().Set("x", new string('a', 50_000));

        var check = Task.Run(() => StilFormValidator.Validate(form, answers));
        Assert.False((await check.WaitAsync(TimeSpan.FromSeconds(20))).IsValid);
    }

    // ---- Conditions

    [Theory]
    [InlineData(Type.Text, "\"Acme AB\"", Op.Contains, "acme", true)]
    [InlineData(Type.Text, "\"Acme AB\"", Op.DoesNotContain, "acme", false)]
    [InlineData(Type.Text, "\"Acme AB\"", Op.StartsWith, "ACME", true)]
    [InlineData(Type.Text, "\"Acme AB\"", Op.EndsWith, "x", false)]
    [InlineData(Type.Text, "null", Op.IsNot, "acme", true)]
    [InlineData(Type.Text, "null", Op.Contains, "acme", false)]
    [InlineData(Type.Text, "\" \"", Op.IsEmpty, null, true)]
    [InlineData(Type.Number, "10", Op.GreaterThan, "9.5", true)]
    [InlineData(Type.Number, "10", Op.Is, "10.0", true)]
    [InlineData(Type.Number, "10", Op.LessThan, "10", false)]
    [InlineData(Type.Number, "null", Op.LessThan, "10", false)]
    [InlineData(Type.Rating, "2", Op.AtMost, "2", true)]
    [InlineData(Type.Date, "\"2026-12-28\"", Op.AtLeast, "2026-12-28", true)]
    [InlineData(Type.Time, "\"08:30\"", Op.LessThan, "08:30", false)]
    [InlineData(Type.Choice, "\"a\"", Op.Is, "a", true)]
    [InlineData(Type.Choice, "\"a\"", Op.Is, "A", false)]
    [InlineData(Type.Choice, "\"a\"", Op.IsNot, "A", true)]
    [InlineData(Type.Choices, "[\"a\", \"b\"]", Op.Contains, "b", true)]
    [InlineData(Type.Choices, "[\"a\", \"b\"]", Op.DoesNotContain, "A", true)]
    [InlineData(Type.Checkbox, "null", Op.Is, "false", true)]
    [InlineData(Type.Checkbox, "true", Op.Is, "false", false)]
    [InlineData(Type.File, "[{ \"name\": \"a\", \"size\": 1 }]", Op.IsNotEmpty, null, true)]
    [InlineData(Type.Signature, "null", Op.IsNotEmpty, null, false)]
    public void AConditionComparesTheAnswer(Type type, string answer, Op op, string? value, bool shows) =>
        Assert.Equal(shows, Shows(type, answer, When("a", op, value)));

    [Fact]
    public void AConditionTakesSeveralValuesAndRules()
    {
        Assert.True(Shows(Type.Choice, "\"b\"", When("a", Op.IsOneOf, values: ["a", "b"])));
        Assert.False(Shows(Type.Choice, "\"b\"", When("a", Op.IsNotOneOf, values: ["a", "b"])));
        Assert.True(Shows(Type.Choices, "[\"b\"]", When("a", Op.IsOneOf, values: ["a", "b"])));
        Assert.True(Shows(Type.Number, "5", When("a", Op.Between, "5", "6")));
        Assert.False(Shows(Type.Number, "7", When("a", Op.Between, "5", "6")));

        var either = When("a", Op.LessThan, "0");
        either.Logic = StilFilterLogic.Or;
        either.Groups.Add(When("a", Op.GreaterThan, "100"));
        Assert.True(Shows(Type.Number, "101", either));
        Assert.False(Shows(Type.Number, "50", either));
        either.Logic = StilFilterLogic.And;
        Assert.False(Shows(Type.Number, "101", either));
        Assert.True(Shows(Type.Number, "50", new StilFilter()));
    }

    // Whether a required field with the condition shows: when it does, it lacks an answer.
    private static bool Shows(Type type, string answer, StilFilter condition)
    {
        var first = new StilFormField { Key = "a", Type = type };
        if (type is Type.Choice or Type.Choices)
        {
            first.Options = [new("a"), new("b"), new("A")];
        }

        var form = Form(first, new StilFormField { Key = "x", Required = true, ShowWhen = condition });
        return StilFormValidator.Validate(form, StilFormJson.DeserializeAnswers($$"""{ "a": {{answer}} }""")).Errors.Any(error => error.Field == "x");
    }

    // ---- Messages

    [Fact]
    public void MessagesFollowTheCulture()
    {
        var number = new StilFormField { Type = Type.Number, Max = "1200.5" };
        var date = new StilFormField { Type = Type.Date, Min = "2026-12-28" };

        InCulture("en-US", () => Assert.Equal("Enter 1,200.5 or less.", Assert.Single(Check(number, "2000").Errors).Message));
        InCulture("sv-SE", () =>
        {
            Assert.Equal("Ange 1\u00A0200,5 eller mindre.", Assert.Single(Check(number, "2000").Errors).Message);
            Assert.Equal("Välj 2026-12-28 eller senare.", Assert.Single(Check(date, "\"2026-12-27\"").Errors).Message);
        });
    }

    [Fact]
    public void APatternHasItsOwnMessageAndALocalizerIsUsed()
    {
        var own = new StilFormField { Pattern = "[0-9]+", PatternText = "Digits only." };
        Assert.Equal("Digits only.", Assert.Single(Check(own, "\"abc\"").Errors).Message);

        var form = Form(new StilFormField { Key = "x", Required = true });
        Assert.Equal("Form.Required!", Assert.Single(StilFormValidator.Validate(form, new(), new Shouting()).Errors).Message);
    }

    private sealed class Shouting : IStilLocalizer
    {
        public string? GetText(string key, CultureInfo culture) => key + "!";
    }
}
