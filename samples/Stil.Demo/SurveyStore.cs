using System.Text.Json;
using Stil.Blazor;
using Stil.Blazor.Components;

namespace Stil.Demo;

/// <summary>An answer to the survey, with the survey as it was then, so it can be read after the questions change.</summary>
public sealed record SurveyAnswer(DateTime Time, StilFormData Survey, StilFormAnswers Answers);

/// <summary>
/// The survey about a delivery and its answers, in memory for one visitor of the demo. It is the
/// server's side: it gets the answers as JSON, as an API would, and checks them with the survey's own rules.
/// </summary>
public sealed class SurveyStore(OrderStore orders, IStilLocalizer texts)
{
    private readonly List<SurveyAnswer> _answers =
    [
        new(DateTime.Today.AddDays(-1).AddHours(16.5), Seed, new StilFormAnswers().Set("score", 5).Set("order", 1003).Set("contact", false)),
        new(DateTime.Today.AddDays(-2).AddHours(9.2), Seed, new StilFormAnswers().Set("score", 2).Set("wrong", new[] { "late", "other" })
            .Set("tell", "It came on Friday, not Wednesday, and the driver could not find us.").Set("order", 1011).Set("contact", true).Set("email", "maja@example.com")),
    ];

    private static readonly StilFormData Seed = StilFormJson.Deserialize("""
        {
          "version": 1,
          "title": "How was your delivery?",
          "description": "Two short steps. Your answer goes straight to the people who packed it.",
          "sections": [
            {
              "step": "The delivery",
              "fields": [
                { "key": "score", "type": "rating", "label": "How was it?", "required": true },
                { "key": "wrong", "type": "choices", "label": "What was not good?", "required": true,
                  "options": [{ "value": "late", "text": "It was late" }, { "value": "damaged", "text": "Something was damaged" }, { "value": "missing", "text": "Something was missing" }, { "value": "other", "text": "Something else" }],
                  "showWhen": { "rules": [{ "field": "score", "operator": "atMost", "value": 3 }] } },
                { "key": "tell", "type": "longText", "label": "Tell us more", "max": 500,
                  "showWhen": { "rules": [{ "field": "score", "operator": "atMost", "value": 3 }] } }
              ]
            },
            {
              "step": "About you",
              "fields": [
                { "key": "order", "type": "number", "label": "Order number", "help": "It is on the packing slip, such as 1003.", "required": true, "min": 1, "decimals": 0 },
                { "key": "contact", "type": "checkbox", "label": "You may contact me about this" },
                { "key": "email", "type": "email", "label": "E-mail", "required": true,
                  "showWhen": { "rules": [{ "field": "contact", "operator": "is", "value": true }] } }
              ]
            }
          ]
        }
        """);

    /// <summary>The survey that customers see.</summary>
    public StilFormData Survey { get; private set; } = Seed;

    /// <summary>The answers, the newest first.</summary>
    public IReadOnlyList<SurveyAnswer> Answers => _answers;

    /// <summary>Makes a changed survey the one that customers see. False when something is wrong with it.</summary>
    public bool Publish(StilFormData survey)
    {
        if (StilFormValidator.ValidateForm(survey).Count > 0)
        {
            return false;
        }

        Survey = survey.Clone();
        return true;
    }

    /// <summary>Takes an answer as it comes over the wire and saves it, or says what is wrong with it.</summary>
    public IReadOnlyList<StilFormError> Receive(string json)
    {
        StilFormAnswers answers;
        try
        {
            answers = StilFormJson.DeserializeAnswers(json);
        }
        catch (JsonException)
        {
            return [new("", "", StilFormErrorKind.Invalid, "The answer could not be read.")];
        }

        var result = StilFormValidator.Validate(Survey, answers, texts);
        if (!result.IsValid)
        {
            return result.Errors;
        }

        // A rule that only the server can check.
        if (result.Answers.GetNumber("order") is { } number && orders.All().All(order => order.Id != number))
        {
            return [new("order", "Order number", StilFormErrorKind.Invalid, "We have no order with that number.")];
        }

        _answers.Insert(0, new SurveyAnswer(DateTime.Now, Survey, result.Answers));
        return [];
    }
}
