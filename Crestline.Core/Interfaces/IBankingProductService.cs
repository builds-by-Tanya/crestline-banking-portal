using Crestline.Core.DTOs.Products;
using Crestline.Core.Enums;

namespace Crestline.Core.Interfaces;

public interface IBankingProductService
{
    Task<IReadOnlyList<BankingProductDto>> GetActiveProductsAsync(
        ProductCategory? category = null,
        CancellationToken cancellationToken = default);

    Task<BankingProductDto> GetProductByIdAsync(
        Guid productId,
        CancellationToken cancellationToken = default);
}
