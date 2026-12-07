using Crestline.Core.DTOs.Products;
using Crestline.Core.Entities;
using Crestline.Core.Enums;
using Crestline.Core.Exceptions;
using Crestline.Core.Interfaces;
using Crestline.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Crestline.Infrastructure.Services;

public sealed class BankingProductService(AppDbContext dbContext) : IBankingProductService
{
    public async Task<IReadOnlyList<BankingProductDto>> GetActiveProductsAsync(
        ProductCategory? category = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.BankingProducts
            .AsNoTracking()
            .Where(p => p.IsActive);

        if (category.HasValue)
            query = query.Where(p => p.Category == category.Value);

        var products = await query
            .OrderBy(p => p.Category)
            .ThenBy(p => p.Name)
            .ToListAsync(cancellationToken);

        return products.Select(ToDto).ToList();
    }

    public async Task<BankingProductDto> GetProductByIdAsync(
        Guid productId,
        CancellationToken cancellationToken = default)
    {
        var product = await dbContext.BankingProducts
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == productId && p.IsActive, cancellationToken);

        if (product is null)
            throw new NotFoundException("Banking product was not found.");

        return ToDto(product);
    }

    private static BankingProductDto ToDto(BankingProduct product) =>
        new(
            product.Id,
            product.Code,
            product.Name,
            product.Category.ToString(),
            product.Description,
            product.InterestRateApr,
            product.MinAnnualIncome,
            product.EligibilityNotes,
            product.RequiresRequestedAmount,
            product.IsActive);
}
