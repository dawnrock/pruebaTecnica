using System.Collections.Concurrent;
using Carglass.TechnicalAssessment.Backend.Entities;

namespace Carglass.TechnicalAssessment.Backend.DL.Repositories;

public class ProductIMRepository : ICrudRepository<Product>
{
    // Diccionario seguro entre hilos: clave = Id (long), valor = producto.
    // El repositorio es SingleInstance, así que varias peticiones lo usan a la vez.
    private readonly ConcurrentDictionary<long, Product> _products = new();

    public ProductIMRepository()
    {
        var seedProduct = new Product
        {
            Id = 1111111,
            ProductName = "Cristal ventanilla delantera",
            ProductType = 25,
            NumTerminal = 933933933,
            SoldAt = "2019-01-09 14:26:17"
        };
        _products.TryAdd(seedProduct.Id, seedProduct);
    }

    // Copia de los valores: quien la reciba no puede alterar la colección interna.
    public IEnumerable<Product> GetAll()
    {
        return _products.Values.ToList();
    }

    // Acceso directo por clave, sin recorrer la colección.
    public Product? GetById(params object[] keyValues)
    {
        var id = Convert.ToInt64(keyValues[0]);
        return _products.TryGetValue(id, out var product) ? product : null;
    }

    // TryAdd es atómico: con dos altas simultáneas del mismo Id solo una lo consigue.
    public void Create(Product item)
    {
        if (!_products.TryAdd(item.Id, item))
        {
            throw new InvalidOperationException($"Ya existe un producto con Id {item.Id}.");
        }
    }

    // TryUpdate sustituye solo si nadie lo ha cambiado o borrado entretanto.
    public void Update(Product item)
    {
        if (!_products.TryGetValue(item.Id, out var current) || !_products.TryUpdate(item.Id, item, current))
        {
            throw new KeyNotFoundException($"No existe un producto con Id {item.Id}.");
        }
    }

    // TryRemove borra de forma atómica y devuelve false si no existía.
    public void Delete(Product item)
    {
        if (!_products.TryRemove(item.Id, out _))
        {
            throw new KeyNotFoundException($"No existe un producto con Id {item.Id}.");
        }
    }
}
