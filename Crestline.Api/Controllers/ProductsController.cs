using Crestline.Core.DTOs.Products;
using Crestline.Core.Enums;
using Crestline.Core.Exceptions;
using Crestline.Core.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Crestline.Api.Controllers;

[ApiController]
[Route("api/products")]
public sealed class ProductsController(IBankingProductService productService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<BankingProductDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<BankingProductDto>>> GetProducts(
        [FromQuery] string? category,
        CancellationToken cancellationToken)
    {
        ProductCategory? parsedCategory = null;
        if (!string.IsNullOrWhiteSpace(category))
        {
            if (!Enum.TryParse<ProductCategory>(category, ignoreCase: true, out var value) ||
                !Enum.IsDefined(value))
            {
                throw new DomainValidationException(
                    "Invalid product category filter.",
                    new Dictionary<string, string[]>
                    {
                        ["category"] = ["Supported categories: SavingsAccount, CheckingAccount, CreditCard, PersonalLoan, TermDeposit."]
                    });
            }
            parsedCategory = value;
        }

        var products = await productService.GetActiveProductsAsync(parsedCategory, cancellationToken);
        return Ok(products);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<BankingProductDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BankingProductDto>> GetProductById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var product = await productService.GetProductByIdAsync(id, cancellationToken);
        return Ok(product);
    }
}
