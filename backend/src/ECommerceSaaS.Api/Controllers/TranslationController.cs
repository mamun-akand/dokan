using ECommerceSaaS.Application.Interfaces.Services;
using ECommerceSaaS.Shared.Models;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceSaaS.Api.Controllers;

[Route("api/translate")]
public sealed class TranslationController : ApiControllerBase
{
    private readonly ITranslationService _translation;

    public TranslationController(ITranslationService translation) => _translation = translation;

    [HttpGet]
    public async Task<ActionResult<ApiResponse<TranslationResponse>>> Suggest([FromQuery] string text, [FromQuery] string to, CancellationToken ct) =>
        Ok(Success(new TranslationResponse(await _translation.SuggestAsync(text ?? string.Empty, to ?? "en", ct))));
}

public sealed record TranslationResponse(string? Suggestion);
