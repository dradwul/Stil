using Microsoft.AspNetCore.Components.Forms;

namespace Stil.Blazor.Components;

/// <summary>
/// What <c>StilJsonForm</c> gives when the user submits a form that breaks no rule.
/// </summary>
/// <param name="Answers">The answers of the fields that show, checked.</param>
/// <param name="Files">
/// The files the user chose, by field key. Read them with <c>OpenReadStream</c> while the form is
/// on the page. The answer has their names and sizes; put the id of what you stored in it with
/// <see cref="StilFormAnswers.Set"/> and a list of <see cref="StilFormFile"/>.
/// </param>
public sealed record StilFormSubmission(StilFormAnswers Answers, IReadOnlyDictionary<string, IReadOnlyList<IBrowserFile>> Files);
