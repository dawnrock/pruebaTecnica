using Carglass.TechnicalAssessment.Backend.Entities;

namespace Carglass.TechnicalAssessment.Backend.DL.Repositories;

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

    public IEnumerable<Product> GetAll()
    {
        return _products.ToList();
    }

    public Product? GetById(params object[] keyValues)
    {
        var id = Convert.ToInt64(keyValues[0]);
        return _products.SingleOrDefault(x => x.Id == id);
    }

    public void Create(Product item)
    {
        _products.Add(item);
    }

    public void Update(Product item)
    {
        // ✅ Mismo patrón que ClientIMRepository: SingleOrDefault devuelve null si no existe...
        var toUpdateItem = _products.SingleOrDefault(x => x.Id == item.Id);

        // ...y se lanza una excepción con un mensaje claro.
        if (toUpdateItem is null)
        {
            throw new KeyNotFoundException($"No existe un producto con Id {item.Id}.");
        }

        // Se modifican las propiedades del objeto existente.
        toUpdateItem.ProductName = item.ProductName;
        toUpdateItem.ProductType = item.ProductType;
        toUpdateItem.NumTerminal = item.NumTerminal;
        toUpdateItem.SoldAt = item.SoldAt;
    }

    public void Delete(Product item)
    {
        var toDeleteItem = _products.Single(x => x.Id == item.Id);

        _products.Remove(toDeleteItem);
    }
}