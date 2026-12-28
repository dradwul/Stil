using System.Globalization;
using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Stil.Blazor.Components;
using Type = Stil.Blazor.Components.StilFormFieldType;

namespace Stil.Blazor.Tests;

public class StilJsonFormTests : BunitContext
{
    private readonly List<StilFormSubmission> _sent = [];

    public StilJsonFormTests() => JSInterop.Mode = JSRuntimeMode.Loose;

    private IRenderedComponent<StilJsonForm> Show(StilFormData form, StilFormAnswers? answers = null) =>
        Render<StilJsonForm>(parameters => parameters
            .Add(component => component.Form, form)
            .Add(component => component.Answers, answers)
            .Add(component => component.OnSubmit, submission => _sent.Add(submission)));

    private static StilFormData Form(string fields) =>
        StilFormJson.Deserialize($$"""{ "sections": [ { "fields": [ {{fields}} ] } ] }""");

    // Three steps, where the box in the second decides whether the third shows.
    private static StilFormData Steps() => StilFormJson.Deserialize("""
        {
          "title": "Report",
          "sections": [
            { "step": "Damage", "title": "The damage", "fields": [
              { "key": "title", "label": "Title", "required": true },
              { "key": "kind", "type": "choice", "label": "Kind", "options": ["Dent", "Other"], "required": true },
              { "key": "other", "label": "Which?", "required": true, "showWhen": { "rules": [ { "field": "kind", "operator": "is", "value": "Other" } ] } } ] },
            { "step": "Photos", "fields": [
              { "key": "photo", "type": "file", "label": "Photo", "accept": ".jpg" },
              { "key": "insured", "type": "checkbox", "label": "Insured" } ] },
            { "step": "Insurance", "showWhen": { "rules": [ { "field": "insured", "operator": "is", "value": true } ] }, "fields": [
              { "key": "email", "type": "email", "label": "E-mail", "required": true } ] }
          ]
        }
        """);

    // The fields on the current step, by label; hidden steps are left out.
    private static List<string> Labels(IRenderedComponent<StilJsonForm> cut) =>
        [.. cut.FindAll(".stil-field").Where(field => field.Closest("[hidden]") is null)
            .Select(field => (field.QuerySelector(".stil-label") ?? field.QuerySelector(".stil-check"))!.TextContent.Trim())];

    private static List<string> Errors(IRenderedComponent<StilJsonForm> cut) =>
        [.. cut.FindAll(".stil-field-error").Where(error => error.Closest("[hidden]") is null).Select(error => error.TextContent.Trim())];

    private static List<string> StepTitles(IRenderedComponent<StilJsonForm> cut) =>
        [.. cut.FindAll(".stil-step-title").Select(step => string.Concat(step.ChildNodes.OfType<IText>().Select(text => text.Text)).Trim())];

    private static string? CurrentStep(IRenderedComponent<StilJsonForm> cut) =>
        cut.FindAll(".stil-wizard-title").Single(title => title.Closest("[hidden]") is null).TextContent;

    private static void Submit(IRenderedComponent<StilJsonForm> cut) => cut.Find("form").Submit();

    private static IElement Field(IRenderedComponent<StilJsonForm> cut, string name) => cut.Find($"[name={name}]");

    [Fact]
    public void EachTypeGetsItsInput()
    {
        var many = string.Join(", ", Enumerable.Range(1, 13).Select(number => $"\"{number}\""));
        var cut = Show(Form($$"""
            { "key": "a", "label": "A", "help": "Help", "placeholder": "Like this", "required": true },
            { "key": "b", "type": "longText", "label": "B" },
            { "key": "c", "type": "email", "label": "C" },
            { "key": "d", "type": "number", "label": "D", "min": 0, "decimals": 0 },
            { "key": "e", "type": "date", "label": "E", "min": "2026-01-01" },
            { "key": "f", "type": "time", "label": "F" },
            { "key": "g", "type": "choice", "label": "G", "options": ["x", { "value": "y", "text": "Why" }], "required": true },
            { "key": "h", "type": "choice", "label": "H", "options": ["x", "y"] },
            { "key": "i", "type": "choices", "label": "I", "options": ["x", "y"] },
            { "key": "j", "type": "choices", "label": "J", "options": [{{many}}] },
            { "key": "k", "type": "checkbox", "label": "K" },
            { "key": "l", "type": "rating", "label": "L", "max": 3 },
            { "key": "m", "type": "file", "label": "M", "max": 2, "accept": ".pdf" },
            { "key": "n", "type": "signature", "label": "N" }
            """));

        Assert.Equal(["A *", "B", "C", "D", "E", "F", "G *", "H", "I", "J", "K", "L", "M", "N"], Labels(cut));
        var text = Field(cut, "a");
        Assert.Equal("Like this", text.GetAttribute("placeholder"));
        Assert.True(text.HasAttribute("required"));
        Assert.Equal("Help", cut.Find($"#{text.GetAttribute("aria-describedby")}").TextContent);
        Assert.Equal("TEXTAREA", Field(cut, "b").TagName);
        Assert.Equal("email", Field(cut, "c").GetAttribute("type"));
        Assert.Equal("numeric", Field(cut, "d").GetAttribute("inputmode"));
        Assert.Equal(("date", "2026-01-01"), (Field(cut, "e").GetAttribute("type"), Field(cut, "e").GetAttribute("min")));
        Assert.Equal("time", Field(cut, "f").GetAttribute("type"));
        Assert.Equal(["x", "Why"], cut.FindComponent<StilRadioGroup<string>>().FindAll("label").Select(label => label.TextContent.Trim()));
        Assert.Equal(["Choose…", "x", "y"], cut.FindAll("select[name=h] option").Select(option => option.TextContent));
        Assert.Equal(2, cut.FindAll("input[type=checkbox][name=i]").Count);
        Assert.Single(cut.FindAll(".stil-multi-select"));
        Assert.Equal(3, cut.FindAll(".stil-rating input").Count);
        Assert.True(cut.Find("input[type=file]").HasAttribute("multiple"));
        Assert.Single(cut.FindAll(".stil-signature"));
        Assert.Contains("Fields marked with * are required.", cut.Markup);
        Assert.True(cut.Find("form").HasAttribute("novalidate"));
    }

    [Fact]
    public void AnswersAreSubmittedAsJson()
    {
        var cut = Show(Form("""
            { "key": "name", "label": "Name" },
            { "key": "cost", "type": "number", "label": "Cost" },
            { "key": "day", "type": "date", "label": "Day" },
            { "key": "time", "type": "time", "label": "Time" },
            { "key": "size", "type": "choice", "label": "Size", "options": ["S", "M"], "required": true },
            { "key": "days", "type": "choices", "label": "Days", "options": ["Mon", "Tue", "Wed"] },
            { "key": "ok", "type": "checkbox", "label": "OK" },
            { "key": "score", "type": "rating", "label": "Score" }
            """));

        Field(cut, "name").Change("Maja");
        Field(cut, "cost").Change("12.5");
        Field(cut, "day").Change("2026-12-28");
        Field(cut, "time").Change("14:30");
        cut.FindAll("input[type=radio]")[1].Change("M");
        cut.FindAll("input[name=days]")[2].Change(true);
        cut.FindAll("input[name=days]")[0].Change(true);
        Field(cut, "ok").Change(true);
        cut.FindAll(".stil-rating input")[3].Change("4");
        Submit(cut);

        Assert.Equal(
            """{"name":"Maja","cost":12.5,"day":"2026-12-28","time":"14:30","size":"M","days":["Mon","Wed"],"ok":true,"score":4}""",
            StilFormJson.SerializeAnswers(Assert.Single(_sent).Answers));
    }

    [Fact]
    public void ErrorsShowAfterAChangeAndOnSubmit()
    {
        var cut = Show(Form("""
            { "key": "name", "label": "Name", "required": true, "max": 3 },
            { "key": "days", "type": "choices", "label": "Days", "options": ["Mon"], "required": true },
            { "key": "photo", "type": "file", "label": "Photo", "required": true }
            """));
        Assert.Empty(Errors(cut));

        Field(cut, "name").Change("Maja");
        Assert.Equal(["Number of characters: at most 3."], Errors(cut));
        Assert.Equal("true", Field(cut, "name").GetAttribute("aria-invalid"));

        Submit(cut);
        Assert.Empty(_sent);
        Assert.Equal(["Number of characters: at most 3.", "Choose at least one option.", "Add a file."], Errors(cut));
        Assert.Equal("true", cut.Find("input[type=file]").GetAttribute("aria-invalid"));
        Assert.Equal("true", cut.Find("input[name=days]").GetAttribute("aria-invalid"));
        Assert.Contains(JSInterop.Invocations, call => call.Identifier == "focusInvalid");

        Field(cut, "name").Change("Ada");
        Assert.Equal(["Choose at least one option.", "Add a file."], Errors(cut));
        cut.Find("input[name=days]").Change(true);
        cut.FindComponent<Microsoft.AspNetCore.Components.Forms.InputFile>().UploadFiles(InputFileContent.CreateFromText("x", "a.txt"));
        Assert.Empty(Errors(cut));
        Submit(cut);
        Assert.Single(_sent);
    }

    [Fact]
    public void AFieldShowsByTheAnswerAndKeepsItsTextWhileItIsHidden()
    {
        var cut = Show(Form("""
            { "key": "kind", "type": "choice", "label": "Kind", "options": ["Dent", "Other"] },
            { "key": "other", "label": "Which?", "required": true, "showWhen": { "rules": [ { "field": "kind", "operator": "is", "value": "Other" } ] } }
            """));
        Assert.Equal(["Kind"], Labels(cut));

        Field(cut, "kind").Change("Other");
        Assert.Equal(["Kind", "Which? *"], Labels(cut));
        Assert.Empty(Errors(cut));
        Field(cut, "other").Change("Rust");

        Field(cut, "kind").Change("Dent");
        Assert.Equal(["Kind"], Labels(cut));
        Submit(cut);
        Assert.False(_sent[0].Answers.Values.ContainsKey("other"));

        Field(cut, "kind").Change("Other");
        Assert.Equal("Rust", Field(cut, "other").GetAttribute("value"));

        // The empty option takes the answer away.
        Field(cut, "kind").Change("");
        Submit(cut);
        Assert.Empty(_sent[1].Answers.Values);
    }

    [Fact]
    public void NextChecksTheStepAndAStepShowsByTheAnswers()
    {
        var cut = Show(Steps());
        Assert.Equal(["Damage", "Photos"], StepTitles(cut));
        Assert.Equal("Damage", CurrentStep(cut));
        Assert.Contains("Next", cut.Find("button[type=submit]").TextContent);
        Assert.Equal(["H2", "H3", "H4"], cut.FindAll("h2, h3, h4").Select(heading => heading.TagName));

        Submit(cut);
        Assert.Equal("Damage", CurrentStep(cut));
        Assert.Equal(["Fill in this field.", "Choose an option."], Errors(cut));
        Assert.Contains("stil-step-error", cut.FindAll(".stil-step")[0].ClassName);

        Field(cut, "title").Change("Door");
        cut.FindAll("input[type=radio]")[0].Change("Dent");
        Submit(cut);
        Assert.Equal("Photos", CurrentStep(cut));
        Assert.Contains("Send", cut.Find("button[type=submit]").TextContent);

        Field(cut, "insured").Change(true);
        Assert.Equal(["Damage", "Photos", "Insurance"], StepTitles(cut));
        Assert.Contains("Next", cut.Find("button[type=submit]").TextContent);
        Submit(cut);
        Assert.Equal("Insurance", CurrentStep(cut));
        Assert.Empty(Errors(cut));

        // Back, and without the insurance the second step is the last again.
        cut.FindAll("button").Single(button => button.TextContent.Contains("Back")).Click();
        Assert.Equal("Photos", CurrentStep(cut));
        Field(cut, "insured").Change(false);
        Submit(cut);
        Assert.Equal("""{"title":"Door","kind":"Dent","insured":false}""", StilFormJson.SerializeAnswers(Assert.Single(_sent).Answers));
    }

    [Fact]
    public void ASectionNamedAsItsStepHasNoHeadingOfItsOwn()
    {
        var form = Steps();
        form.Sections[0].Title = "Damage";

        Assert.Equal(["Report", "Damage"], Show(form).FindAll("h2, h3, h4").Select(heading => heading.TextContent));
    }

    [Fact]
    public void ChosenFilesStayWhileAnotherStepShows()
    {
        var cut = Show(Steps(), new StilFormAnswers().Set("title", "Door").Set("kind", "Dent").Set("insured", true));
        Submit(cut);
        cut.FindComponent<Microsoft.AspNetCore.Components.Forms.InputFile>().UploadFiles(InputFileContent.CreateFromText("photo", "door.jpg", contentType: "image/jpeg"));
        Submit(cut);
        Assert.Equal("Insurance", CurrentStep(cut));
        // Its input stays on the page, or the browser could not read the file.
        Assert.NotNull(cut.Find("input[type=file]").Closest("[hidden]"));

        Field(cut, "email").Change("maja@example.com");
        Submit(cut);

        var submission = Assert.Single(_sent);
        Assert.Equal("door.jpg", Assert.Single(submission.Files["photo"]).Name);
        Assert.Equal(new StilFormFile("door.jpg", 5, "image/jpeg"), Assert.Single(submission.Answers.GetFiles("photo")));
    }

    [Fact]
    public void SubmitGoesToTheFirstStepWithAnError()
    {
        var answers = new StilFormAnswers().Set("title", "Door").Set("kind", "Dent");
        var cut = Show(Steps(), answers);
        Submit(cut);

        // The app changed the answers meanwhile.
        answers.Set("title", null);
        Submit(cut);

        Assert.Empty(_sent);
        Assert.Equal("Damage", CurrentStep(cut));
        Assert.Equal(["Fill in this field."], Errors(cut));
    }

    [Fact]
    public async Task ErrorsFromTheServerShowAtTheirFields()
    {
        var cut = Show(Steps(), new StilFormAnswers().Set("title", "Door").Set("kind", "Dent"));
        Submit(cut);

        await cut.InvokeAsync(() => cut.Instance.ShowErrorsAsync(
        [
            new("title", "Title", StilFormErrorKind.Invalid, "Already reported."),
            new("email", "E-mail", StilFormErrorKind.Invalid, "Not known."),
        ]));

        Assert.Equal("Damage", CurrentStep(cut));
        Assert.Equal(["Already reported."], Errors(cut));
        Assert.Equal("E-mail: Not known.", cut.Find("[role=alert]").TextContent.Trim());

        Field(cut, "title").Change("Left door");
        Assert.Empty(Errors(cut));
    }

    [Fact]
    public void SavedAnswersAreShownAndSavedFilesCanBeRemoved()
    {
        var saved = new StilFormAnswers().Set("name", "Maja").Set("days", new[] { "Tue" })
            .Set("files", new[] { new StilFormFile("a.pdf", 5, null, "1"), new StilFormFile("b.pdf", 5, null, "2") });
        var cut = Show(Form("""
            { "key": "name", "label": "Name" },
            { "key": "days", "type": "choices", "label": "Days", "options": ["Mon", "Tue"] },
            { "key": "files", "type": "file", "label": "Files", "max": 3 }
            """), saved);

        Assert.Equal("Maja", Field(cut, "name").GetAttribute("value"));
        Assert.Equal([false, true], cut.FindAll("input[name=days]").Select(box => box.HasAttribute("checked")));
        Assert.Equal(["a.pdf", "b.pdf"], cut.FindAll(".stil-file-list-name").Select(name => name.TextContent));

        cut.Find("[aria-label='Remove a.pdf']").Click();
        cut.FindComponent<Microsoft.AspNetCore.Components.Forms.InputFile>().UploadFiles(InputFileContent.CreateFromText("x", "c.pdf"));
        Submit(cut);

        Assert.Equal([("b.pdf", "2"), ("c.pdf", null)], Assert.Single(_sent).Answers.GetFiles("files").Select(file => (file.Name, file.Id)));
    }

    [Fact]
    public void TextThatIsNotANumberStaysAndStopsTheForm()
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
        try
        {
            CheckNumbers();
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    private void CheckNumbers()
    {
        var cut = Show(Form("""{ "key": "cost", "type": "number", "label": "Cost" }"""));

        Field(cut, "cost").Change("a lot");
        Assert.Equal("a lot", Field(cut, "cost").GetAttribute("value"));
        Assert.Equal(["Enter a number."], Errors(cut));
        Submit(cut);
        Assert.Empty(_sent);

        Field(cut, "cost").Change("1,200.50");
        Assert.Equal("1200.5", Field(cut, "cost").GetAttribute("value"));
        Submit(cut);
        Assert.Equal(1200.5m, Assert.Single(_sent).Answers.GetNumber("cost"));
    }

    [Theory]
    [InlineData("sv-SE", "1 200,5", "1200.5")]
    [InlineData("sv-SE", "1\u00A0200", "1200")]
    [InlineData("sv-SE", "12.5", "12.5")]
    [InlineData("sv-SE", "\u22125", "-5")]
    [InlineData("sv-SE", "1,2,3", null)]
    [InlineData("en-US", "1,200.5", "1200.5")]
    [InlineData("en-US", "1,5", null)]
    [InlineData("en-US", "1,2000", null)]
    [InlineData("da-DK", "1.200.000", "1200000")]
    [InlineData("da-DK", "12.5", null)]
    [InlineData("da-DK", "12,5", "12.5")]
    [InlineData("en-US", "", null)]
    [InlineData("en-US", "1e5", null)]
    public void NumbersAreReadInTheCulture(string culture, string text, string? number) =>
        Assert.Equal(number, StilFormSlot.ParseNumber(text, CultureInfo.GetCultureInfo(culture))?.ToString(CultureInfo.InvariantCulture));

    [Fact]
    public void ASignatureIsKeptWhenTheFormRenders()
    {
        var cut = Show(Form("""{ "key": "sign", "type": "signature", "label": "Signature", "required": true }, { "key": "name", "label": "Name" }"""));

        cut.InvokeAsync(() => cut.FindComponent<StilSignaturePad>().Instance.OnStroke([1, 2, 0.5, 3, 4, 0.5], 600, 150));
        var signature = cut.FindComponent<StilSignaturePad>().Instance.Value;
        Assert.NotNull(signature);
        Field(cut, "name").Change("Maja");
        Assert.Same(signature, cut.FindComponent<StilSignaturePad>().Instance.Value);

        Submit(cut);
        Assert.Equal(2, Assert.Single(Assert.Single(_sent).Answers.GetSignature("sign")!.Strokes).Count);
    }

    [Fact]
    public void TheFormsLanguageIsUsedForItsTexts()
    {
        var form = Form("""{ "key": "namn", "label": "Namn", "required": true }, { "key": "fil", "type": "file", "label": "Fil" }""");
        form.Language = "sv";
        var cut = Show(form);
        Submit(cut);

        Assert.Equal("sv", cut.Find(".stil-json-form").GetAttribute("lang"));
        Assert.Equal(["Fyll i fältet."], Errors(cut));
        Assert.Contains("Skicka", cut.Find("button[type=submit]").TextContent);
        Assert.Contains("Dra filer hit", cut.Markup);
    }

    [Fact]
    public void AChangeIsRaisedWithTheAnswersAndDisabledStopsTheForm()
    {
        StilFormAnswers? raised = null;
        var cut = Render<StilJsonForm>(parameters => parameters
            .Add(component => component.Form, Form("""{ "key": "name", "label": "Name" }"""))
            .Add(component => component.AnswersChanged, answers => raised = answers)
            .Add(component => component.OnSubmit, submission => _sent.Add(submission)));
        Field(cut, "name").Change("Maja");
        Assert.Equal("Maja", raised!.GetText("name"));

        cut.Render(parameters => parameters.Add(component => component.Disabled, true));
        Assert.True(Field(cut, "name").HasAttribute("disabled"));
        Assert.Equal("Maja", Field(cut, "name").GetAttribute("value"));
        Submit(cut);
        Assert.Empty(_sent);
    }

    [Fact]
    public async Task TheFormCannotBeSentBeforeItIsInteractive()
    {
        await using var renderer = new Microsoft.AspNetCore.Components.Web.HtmlRenderer(Services, Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance);
        var parameters = ParameterView.FromDictionary(new Dictionary<string, object?> { [nameof(StilJsonForm.Form)] = Steps() });
        var html = await renderer.Dispatcher.InvokeAsync(async () => (await renderer.RenderComponentAsync<StilJsonForm>(parameters)).ToHtmlString());

        Assert.Matches("<button[^>]*type=\"submit\"[^>]*disabled", html);
        Assert.False(Show(Steps()).Find("button[type=submit]").HasAttribute("disabled"));
    }

    [Fact]
    public void AFormWithAMistakeThrowsWhatIsWrong()
    {
        var error = Assert.Throws<StilFormException>(() => Show(Form("""{ "key": "a", "type": "choice", "label": "A" }""")));

        Assert.Equal(StilFormIssueKind.InvalidOptions, Assert.Single(error.Issues).Kind);
    }
}
