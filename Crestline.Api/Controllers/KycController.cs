using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Crestline.Core.DTOs.Kyc;
using Crestline.Core.Enums;
using Crestline.Core.Exceptions;
using Crestline.Core.Interfaces;
using Crestline.Core.Options;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Crestline.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/kyc")]
public sealed class KycController(
    IKycService kycService,
    IOptions<JwtOptions> jwtOptions) : ControllerBase
{
    public sealed class UploadKycFormRequest
    {
        public IFormFile? File { get; set; }
        public KycDocumentType DocumentType { get; set; }
        public Guid? ProductApplicationId { get; set; }
    }

    [HttpPost("upload")]
    [RequestSizeLimit(10 * 1024 * 1024)]
    [ProducesResponseType<KycDocumentDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<KycDocumentDto>> Upload(
        [FromForm] UploadKycFormRequest form,
        CancellationToken cancellationToken)
    {
        if (form.File is null)
        {
            throw new DomainValidationException(
                "A KYC document file is required.",
                new Dictionary<string, string[]>
                {
                    ["File"] = ["Select a PDF, JPG, or PNG file to upload."]
                });
        }

        var userId = GetAuthenticatedUserId();
        await using var stream = form.File.OpenReadStream();

        var command = new KycUploadCommand(
            form.DocumentType,
            form.ProductApplicationId,
            form.File.FileName,
            form.File.ContentType,
            form.File.Length,
            stream);

        var created = await kycService.UploadDocumentAsync(userId, command, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpGet("documents")]
    [ProducesResponseType<IReadOnlyList<KycDocumentDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<KycDocumentDto>>> GetDocuments(
        CancellationToken cancellationToken)
    {
        var userId = GetAuthenticatedUserId();
        var docs = await kycService.GetUserDocumentsAsync(userId, cancellationToken);
        return Ok(docs);
    }

    [HttpGet("documents/{id:guid}/download-url")]
    [ProducesResponseType<KycDownloadUrlDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<KycDownloadUrlDto>> GetDownloadUrl(
        Guid id,
        CancellationToken cancellationToken)
    {
        var userId = GetAuthenticatedUserId();
        var role = GetAuthenticatedUserRole();
        var apiBaseUrl = $"{Request.Scheme}://{Request.Host}";
        var result = await kycService.GetDocumentDownloadUrlAsync(id, userId, role, apiBaseUrl, cancellationToken);

        if (result.Url.EndsWith("/local-file", StringComparison.Ordinal))
        {
            var exp = result.ExpiresAt.ToUnixTimeSeconds();
            var sig = ComputeLocalSignature(id, userId, role, exp);
            var signedUrl = $"{result.Url}?uid={userId:D}&role={role}&exp={exp}&sig={sig}";
            return Ok(new KycDownloadUrlDto(signedUrl, result.ExpiresAt));
        }

        return Ok(result);
    }

    [AllowAnonymous]
    [HttpGet("documents/{id:guid}/local-file")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DownloadLocalFile(
        Guid id,
        [FromQuery] Guid uid,
        [FromQuery] string role,
        [FromQuery] long exp,
        [FromQuery] string sig,
        CancellationToken cancellationToken)
    {
        if (exp < DateTimeOffset.UtcNow.ToUnixTimeSeconds())
            throw new UnauthorizedException("Download link has expired.");

        if (!Enum.TryParse<UserRole>(role, out var parsedRole))
            throw new UnauthorizedException("Invalid download role.");

        var expected = ComputeLocalSignature(id, uid, parsedRole, exp);
        if (!CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(expected),
                Encoding.UTF8.GetBytes(sig ?? string.Empty)))
        {
            throw new UnauthorizedException("Invalid download signature.");
        }

        var (content, contentType, fileName) =
            await kycService.OpenLocalDocumentAsync(id, uid, parsedRole, cancellationToken);
        Response.Headers.ContentDisposition =
            $"inline; filename=\"{Path.GetFileName(fileName).Replace("\"", string.Empty)}\"";
        return File(content, contentType);
    }

    [HttpDelete("documents/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteDocument(
        Guid id,
        CancellationToken cancellationToken)
    {
        var userId = GetAuthenticatedUserId();
        await kycService.DeleteDocumentAsync(id, userId, cancellationToken);
        return NoContent();
    }

    private Guid GetAuthenticatedUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!Guid.TryParse(raw, out var userId))
            throw new UnauthorizedException("Invalid authentication token.");
        return userId;
    }

    private UserRole GetAuthenticatedUserRole()
    {
        var raw = User.FindFirstValue(ClaimTypes.Role);
        return Enum.TryParse<UserRole>(raw, out var role) ? role : UserRole.Customer;
    }

    private string ComputeLocalSignature(Guid documentId, Guid userId, UserRole role, long expiresUnix)
    {
        var key = string.IsNullOrWhiteSpace(jwtOptions.Value.SigningKey)
            ? "crestline-dev-only-fallback-signing-key-32chars"
            : jwtOptions.Value.SigningKey;

        var payload = $"{documentId:D}:{userId:D}:{role}:{expiresUnix}";
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(key));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
