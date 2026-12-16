using Carglass.TechnicalAssessment.Backend.Entities;

namespace Carglass.TechnicalAssessment.Backend.DL.Repositories;

// En memoria no hay E/S real: se devuelven tareas ya completadas
// (Task.FromResult / Task.CompletedTask) para cumplir el contrato asíncrono.
public class ProductIMRepository : ICrudRepository<Product>
{
    private ICollection<Product> _products;

    public ProductIMRepository()
    {
        _products = new HashSet<Product>()
        {
            new Product()
            {
                Id = 1111111,
                ProductName = "Cristal ventanilla delantera",
                ProductType = 25,
                NumTerminal = 933933933,
                SoldAt = "2019-01-09 14:26:17"
            }
        };
    }

    public Task<IEnumerable<Product>> GetAllAsync(CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult<IEnumerable<Product>>(_products.ToList());
    }

    public Task<Product?> GetByIdAsync(object id, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        var key = Convert.ToInt64(id);
        return Task.FromResult(_products.SingleOrDefault(x => x.Id == key));
    }

    public Task CreateAsync(Product item, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        _products.Add(item);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Product item, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        // SingleOrDefault devuelve null si no existe y se informa con un mensaje claro.
        var toUpdateItem = _products.SingleOrDefault(x => x.Id == item.Id);
        if (toUpdateItem is null)
        {
            return Task.FromException(new KeyNotFoundException($"No existe un producto con Id {item.Id}."));
        }

        toUpdateItem.ProductName = item.ProductName;
        toUpdateItem.ProductType = item.ProductType;
        toUpdateItem.NumTerminal = item.NumTerminal;
        toUpdateItem.SoldAt = item.SoldAt;
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Product item, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        // Single lanza InvalidOperationException si no existe.
        var toDeleteItem = _products.Single(x => x.Id == item.Id);
        _products.Remove(toDeleteItem);
        return Task.CompletedTask;
    }
}
