using AngleSharp.Dom;
using Bunit;
using Stil.Blazor.Components;

namespace Stil.Blazor.Tests;

public class StilFormEditorTests : BunitContext
{
    private StilFormData? _raised;

    public StilFormEditorTests() => JSInterop.Mode = JSRuntimeMode.Loose;

    private IRenderedComponent<StilFormEditor> Edit(StilFormData? form = null) =>
        Render<StilFormEditor>(parameters => parameters
            .Add(editor => editor.Form, form)
            .Add(editor => editor.FormChanged, changed => _raised = changed));

    // Two sections: a, kind (choice) and more, which shows for "Other"; then last.
    private static StilFormData Form() => StilFormJson.Deserialize("""
        {
          "title": "Report",
          "sections": [
            { "title": "First", "fields": [
              { "key": "a", "label": "Name", "required": true },
              { "key": "kind", "type": "choice", "label": "Kind", "options": ["Dent", { "value": "other", "text": "Something else" }] },
              { "key": "more", "label": "Which?", "showWhen": { "rules": [ { "field": "kind", "operator": "is", "value": "other" } ] } } ] },
            { "title": "Second", "fields": [ { "key": "last", "type": "number", "label": "Cost", "min": 1, "max": 9 } ] }
          ]
        }
        """);

    private static IElement Toggle(IRenderedComponent<StilFormEditor> cut, string name) =>
        cut.FindAll(".stil-form-editor-toggle").Single(toggle => toggle.QuerySelector(".stil-text-truncate")!.TextContent == name);

    // The input with a label, in the settings of a field or a section.
    private static IElement Setting(IRenderedComponent<StilFormEditor> cut, string item, string label)
    {
        var panel = cut.Find($"#{Toggle(cut, item).GetAttribute("aria-controls")}");
        var found = panel.QuerySelectorAll("label").First(other => other.TextContent.Trim() == label);
        return found.QuerySelector("input") ?? panel.QuerySelector($"#{found.GetAttribute("for")}")!;
    }

    private static List<string> Settings(IRenderedComponent<StilFormEditor> cut, string item) =>
        [.. cut.Find($"#{Toggle(cut, item).GetAttribute("aria-controls")}").QuerySelectorAll("label").Select(label => label.TextContent.Trim())];

    private static IElement Button(IRenderedComponent<StilFormEditor> cut, string name) =>
        cut.FindAll("button").First(button => (button.GetAttribute("aria-label") ?? button.TextContent.Trim()) == name);

    private static List<string> Problems(IRenderedComponent<StilFormEditor> cut) =>
        [.. cut.FindAll(".stil-form-editor-problem").Select(problem => problem.TextContent.Trim())];

    private static List<string> Preview(IRenderedComponent<StilFormEditor> cut) =>
        [.. cut.FindAll(".stil-json-form .stil-field").Where(field => field.Closest("[hidden]") is null)
            .Select(field => (field.QuerySelector(".stil-label") ?? field.QuerySelector(".stil-check"))!.TextContent.Trim())];

    private static string Status(IRenderedComponent<StilFormEditor> cut) => cut.Find(".stil-form-editor > div > [role=status]").TextContent;

    private List<string> Keys() => [.. _raised!.GetFields().Select(field => field.Key)];

    [Fact]
    public void ANewFormStartsWithASectionAndGetsItsFirstField()
    {
        var cut = Edit();
        Assert.Contains("Add a field to see the form.", cut.Markup);
        Assert.Empty(Problems(cut));

        Button(cut, "Add a field").Click();
        Assert.Equal(["Short text"], Preview(cut));
        Assert.Contains(JSInterop.Invocations, call => call.Identifier == "focusAndSelect");
        Assert.Equal("Short text added.", Status(cut));

        // The key follows the label until it is changed by itself.
        Setting(cut, "Short text", "Label").Input("What is damaged?");
        Assert.Equal(["whatIsDamaged"], Keys());
        Assert.Equal(["What is damaged?"], Preview(cut));
        Setting(cut, "What is damaged?", "Key").Change("damage");
        Setting(cut, "What is damaged?", "Label").Input("Damage?");
        Assert.Equal(["damage"], Keys());
        Assert.Equal("Damage?", _raised!.GetFields().Single().Label);
    }

    [Theory]
    [InlineData("What is damaged?", "whatIsDamaged")]
    [InlineData("Hur många är ni?", "hurMangaArNi")]
    [InlineData("Køn / Æble", "konAeble")]
    [InlineData("E-mail", "eMail")]
    [InlineData("???", "field")]
    public void AKeyIsMadeFromTheLabel(string label, string key) => Assert.Equal(key, StilFormEditor.KeyOf(label));

    [Fact]
    public void NewFieldsGetKeysOfTheirOwn()
    {
        var cut = Edit();
        Button(cut, "Add a field").Click();
        Button(cut, "Add a field").Click();
        Button(cut, "Add a field").Click();

        Assert.Equal(["shortText", "shortText2", "shortText3"], Keys());
        Assert.Empty(StilFormValidator.ValidateForm(_raised!));
    }

    [Theory]
    [InlineData(StilFormFieldType.Text)]
    [InlineData(StilFormFieldType.LongText)]
    [InlineData(StilFormFieldType.Email)]
    [InlineData(StilFormFieldType.Number)]
    [InlineData(StilFormFieldType.Date)]
    [InlineData(StilFormFieldType.Time)]
    [InlineData(StilFormFieldType.Choice)]
    [InlineData(StilFormFieldType.Choices)]
    [InlineData(StilFormFieldType.Checkbox)]
    [InlineData(StilFormFieldType.Rating)]
    [InlineData(StilFormFieldType.File)]
    [InlineData(StilFormFieldType.Signature)]
    public void EachTypeCanBeAddedAndChangedToAnyOther(StilFormFieldType type)
    {
        var cut = Edit();
        cut.Find("select[aria-label=Type]").Change(type.ToString());
        Button(cut, "Add a field").Click();
        Assert.Equal(type, _raised!.GetFields().Single().Type);
        Assert.Empty(Problems(cut));
        Assert.Single(Preview(cut));

        foreach (var other in Enum.GetValues<StilFormFieldType>())
        {
            var name = cut.Find(".stil-form-editor-field .stil-text-truncate").TextContent;
            Setting(cut, name, "Type").Change(type.ToString());
            Setting(cut, name, "Type").Change(other.ToString());
            Assert.Equal(other, _raised!.GetFields().Single().Type);
            Assert.Empty(StilFormValidator.ValidateForm(_raised!));
        }
    }

    [Fact]
    public void TheRulesOfATypeAreEdited()
    {
        var cut = Edit(Form());
        Assert.Null(_raised);
        Toggle(cut, "Cost").Click();
        Assert.Equal(
            ["Label", "Type", "Must be filled in", "Help text", "Example in the empty field", "Lowest", "Highest", "Most decimals", "Show only for some answers", "Key"],
            Settings(cut, "Cost"));

        Setting(cut, "Cost", "Lowest").Change("2.5");
        Setting(cut, "Cost", "Highest").Change("");
        Setting(cut, "Cost", "Most decimals").Change("1");
        Setting(cut, "Cost", "Must be filled in").Change(true);
        Setting(cut, "Cost", "Help text").Input("In euros.");
        var cost = _raised!.GetFields().Last();
        Assert.Equal(("2.5", null, 1, true, "In euros."), (cost.Min, cost.Max, cost.Decimals, cost.Required, cost.Help));

        Setting(cut, "Cost", "Type").Change("File");
        Setting(cut, "Cost", "Largest file, in MB").Change("5");
        Setting(cut, "Cost", "File types").Change("image/*");
        cost = _raised!.GetFields().Last();
        Assert.Equal((null, null, "image/*", 5 * 1024 * 1024L), (cost.Min, cost.Decimals, cost.Accept, cost.MaxFileSize));
        Assert.Equal("5", Setting(cut, "Cost", "Largest file, in MB").GetAttribute("value"));

        Setting(cut, "Cost", "Type").Change("Text");
        Setting(cut, "Cost", "Pattern").Change("[0-9]+");
        Setting(cut, "Cost", "What to say when the answer does not match").Input("Digits.");
        cost = _raised!.GetFields().Last();
        Assert.Equal((null, null, "[0-9]+", "Digits."), (cost.Accept, cost.MaxFileSize, cost.Pattern, cost.PatternText));
        Assert.Empty(Problems(cut));
    }

    [Fact]
    public void OptionsAreLinesAndKeepTheirValues()
    {
        var cut = Edit(Form());
        Toggle(cut, "Kind").Click();
        var options = Setting(cut, "Kind", "Options");
        Assert.Equal("Dent\nother = Something else", options.GetAttribute("value"));

        options.Change("Dent\n\n  Rust \nother = Anything else");
        Assert.Equal([new("Dent"), new("Rust"), new("other", "Anything else")], _raised!.GetFields().ElementAt(1).Options);
        Assert.Empty(Problems(cut));
    }

    [Fact]
    public void AProblemIsListedAndThePreviewWaits()
    {
        var cut = Edit(Form());
        Toggle(cut, "Kind").Click();

        // "more" looks at the option that goes away.
        Setting(cut, "Kind", "Options").Change("Dent");
        Assert.Equal(["Which?: The condition is not complete, or looks at something that is not before it."], Problems(cut));
        Assert.NotNull(Toggle(cut, "Which?").QuerySelector("[role=img]"));
        Assert.Contains("The preview shows the form before these problems.", cut.Markup);
        Assert.Contains("Something else", cut.Find(".stil-json-form").InnerHtml);

        // The option that is gone does not look like the one that is left.
        Toggle(cut, "Which?").Click();
        Assert.Equal(["Choose…", "Dent"], cut.FindAll(".stil-filter-rule select[aria-label=Value] option").Select(option => option.TextContent));
        Assert.Equal("", cut.Find(".stil-filter-rule select[aria-label=Value]").GetAttribute("value"));
        Toggle(cut, "Which?").Click();

        // The problem leads to its field.
        cut.Find(".stil-form-editor-problem").Click();
        Assert.Equal("true", Toggle(cut, "Which?").GetAttribute("aria-expanded"));
        Setting(cut, "Which?", "Show only for some answers").Change(false);
        Assert.Empty(Problems(cut));
        Assert.Null(_raised!.GetFields().ElementAt(2).ShowWhen);
        Assert.DoesNotContain("Something else", cut.Find(".stil-json-form").InnerHtml);
    }

    [Fact]
    public void AConditionLooksAtTheFieldsBefore()
    {
        var cut = Edit(Form());
        Toggle(cut, "Name").Click();
        Assert.True(Setting(cut, "Name", "Show only for some answers").HasAttribute("disabled"));

        Toggle(cut, "Cost").Click();
        Setting(cut, "Cost", "Show only for some answers").Change(true);
        Assert.Single(Problems(cut));
        Assert.Equal(["", "a", "kind", "more"], cut.FindAll(".stil-filter-rule select[aria-label=Field] option").Select(option => option.GetAttribute("value") ?? ""));
        cut.Find(".stil-filter-rule select[aria-label=Field]").Change("kind");
        cut.Find(".stil-filter-rule select[aria-label=Value]").Change("Dent");

        Assert.Empty(Problems(cut));
        var rule = Assert.Single(_raised!.GetFields().Last().ShowWhen!.Rules);
        Assert.Equal(("kind", StilFilterOperator.Is, "Dent"), (rule.Field, rule.Operator, rule.Value));
        Assert.DoesNotContain("Cost", Preview(cut));

        // The preview can be filled in, and keeps its answers when the form changes.
        cut.Find(".stil-json-form [name=kind]").Change("Dent");
        Assert.Contains("Cost", Preview(cut));
        Setting(cut, "Cost", "Label").Input("Price");
        Assert.Contains("Price", Preview(cut));
    }

    [Fact]
    public void ATimeIsComparedWithATime()
    {
        var form = new StilFormData().Add(new StilFormSection()
            .Add(new() { Key = "t", Type = StilFormFieldType.Time, Label = "Time" })
            .Add(new() { Key = "c", Type = StilFormFieldType.Choices, Label = "Days", Options = [new("Mon"), new("Tue")] })
            .Add(new() { Key = "x", Label = "X", ShowWhen = new() { Rules = [new() { Field = "t", Operator = StilFilterOperator.GreaterThan, Value = "08:00" }, new() { Field = "c", Operator = StilFilterOperator.Contains, Value = "Tue" }] } }));
        var cut = Edit(form);
        Toggle(cut, "X").Click();

        var values = cut.FindAll(".stil-filter-rule [aria-label=Value]");
        Assert.Equal(("time", "08:00"), (values[0].GetAttribute("type"), values[0].GetAttribute("value")));
        Assert.Equal("SELECT", values[1].TagName);
        Assert.Contains("is after", cut.FindAll(".stil-filter-rule")[0].TextContent);
        Assert.Empty(Problems(cut));
    }

    [Fact]
    public void ConditionsFollowAChangedKey()
    {
        var cut = Edit(Form());
        Toggle(cut, "Kind").Click();
        Setting(cut, "Kind", "Key").Change("damage");

        Assert.Equal("damage", _raised!.GetFields().ElementAt(2).ShowWhen!.Rules[0].Field);
        Assert.Empty(Problems(cut));

        // The key of a field that came with the form does not follow the label.
        Setting(cut, "Kind", "Label").Input("Type of damage");
        Assert.Equal("damage", _raised!.GetFields().ElementAt(1).Key);

        Setting(cut, "Type of damage", "Key").Change("a");
        Assert.Equal(["Type of damage: Another field has the same key."], Problems(cut));
    }

    [Fact]
    public void FieldsMoveWithinAndBetweenSections()
    {
        var cut = Edit(Form());
        Assert.True(Button(cut, "Move Name up").HasAttribute("disabled"));
        Assert.True(Button(cut, "Move Cost down").HasAttribute("disabled"));

        Button(cut, "Move Name down").Click();
        Assert.Equal(["kind", "a", "more", "last"], Keys());
        Assert.Equal("Name moved down.", Status(cut));

        Button(cut, "Move Which? down").Click();
        Assert.Equal(["more", "last"], _raised!.Sections[1].Fields.Select(field => field.Key));
        Assert.Equal("Which? moved to Second.", Status(cut));
        Button(cut, "Move Which? up").Click();
        Assert.Equal(["kind", "a", "more"], _raised!.Sections[0].Fields.Select(field => field.Key));

        Button(cut, "Move Second up").Click();
        Assert.Equal(["Second", "First"], _raised!.Sections.Select(section => section.Title));
    }

    [Fact]
    public void WhatWasRemovedCanBePutBack()
    {
        var cut = Edit(Form());
        Button(cut, "Remove Kind").Click();
        Assert.Equal(["a", "more", "last"], Keys());
        Assert.Equal("Kind removed.", Status(cut));
        Assert.Single(Problems(cut));
        Button(cut, "Undo").Click();
        Assert.Equal(["a", "kind", "more", "last"], Keys());
        Assert.Empty(Problems(cut));

        Button(cut, "Remove First").Click();
        Assert.Equal(["last"], Keys());
        Button(cut, "Undo").Click();
        Assert.Equal(["First", "Second"], _raised!.Sections.Select(section => section.Title));
        Assert.DoesNotContain(cut.FindAll("button"), button => button.TextContent.Trim() == "Undo");
    }

    [Fact]
    public void ASectionStartsAStepAndThePreviewGoesThere()
    {
        var cut = Edit(Form());
        Toggle(cut, "Second").Click();
        Setting(cut, "Second", "Starts a new step").Change(true);
        Assert.Equal(["First", "Second"], _raised!.Sections.Select(section => section.Step));
        Assert.Equal(["Cost"], Preview(cut));

        Setting(cut, "Second", "The step’s title").Input("");
        Assert.Equal("true", Setting(cut, "Second", "The step’s title").GetAttribute("aria-invalid"));
        Setting(cut, "Second", "The step’s title").Input("Money");
        Assert.Equal(["Cost"], Preview(cut));

        Toggle(cut, "First").Click();
        Assert.Equal(["Name *", "Kind"], Preview(cut));
        Setting(cut, "First", "Starts a new step").Change(false);
        Assert.Equal(["First: The form has steps, so the first section must start one."], Problems(cut));
    }

    [Fact]
    public void TheFormThatWasGivenIsNotChanged()
    {
        var form = Form();
        var before = StilFormJson.Serialize(form);
        var cut = Edit(form);
        Toggle(cut, "Kind").Click();
        Setting(cut, "Kind", "Options").Change("Dent\nother = Changed");
        Setting(cut, "Kind", "Label").Input("Changed");
        Button(cut, "Move Name down").Click();
        Assert.Equal(before, StilFormJson.Serialize(form));

        // The form that was raised comes back with @bind-Form and the panel stays open; the first one starts over.
        cut.Render(parameters => parameters.Add(editor => editor.Form, _raised));
        Assert.Equal("true", Toggle(cut, "Changed").GetAttribute("aria-expanded"));
        cut.Render(parameters => parameters.Add(editor => editor.Form, form));
        Assert.Equal("false", Toggle(cut, "Kind").GetAttribute("aria-expanded"));
    }

    [Fact]
    public void AFormWithProblemsCanBeOpened()
    {
        var form = Form();
        form.Sections[0].Fields[1].Options = [];
        form.Sections[1].Fields[0].Label = "";
        var cut = Edit(form);

        Assert.Contains("Field without a label: Needs a label.", Problems(cut));
        Assert.Empty(cut.FindAll(".stil-json-form"));
    }

    [Fact]
    public void TheTypesCanBeLimitedAndThePreviewLeftOut()
    {
        var cut = Render<StilFormEditor>(parameters => parameters
            .Add(editor => editor.FieldTypes, [StilFormFieldType.Number, StilFormFieldType.Date])
            .Add(editor => editor.ShowPreview, false));

        Assert.Equal(["Number", "Date"], cut.FindAll("select[aria-label=Type] option").Select(option => option.TextContent));
        Button(cut, "Add a field").Click();
        Assert.NotNull(Toggle(cut, "Number"));
        Assert.Empty(cut.FindAll(".stil-form-editor-preview"));
    }

    [Fact]
    public void ThePreviewSendsNothingButSaysThatTheAnswersAreAccepted()
    {
        var cut = Edit(Form());
        cut.Find(".stil-json-form form").Submit();
        Assert.DoesNotContain("The form accepts these answers.", cut.Markup);

        cut.Find(".stil-json-form [name=a]").Change("Maja");
        cut.Find(".stil-json-form form").Submit();
        Assert.Contains("The form accepts these answers.", cut.Markup);
        Assert.Null(_raised);
    }
}
