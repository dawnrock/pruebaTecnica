using System.Collections.Concurrent;
using Carglass.TechnicalAssessment.Backend.Entities;

namespace Carglass.TechnicalAssessment.Backend.DL.Repositories;

// En memoria no hay E/S real: se devuelven tareas ya completadas
// (Task.FromResult / Task.CompletedTask) para cumplir el contrato asíncrono.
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
    public Task<IEnumerable<Product>> GetAllAsync(CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult<IEnumerable<Product>>(_products.Values.ToList());
    }

    // Acceso directo por clave, sin recorrer la colección.
    public Task<Product?> GetByIdAsync(object id, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        var key = Convert.ToInt64(id);
        return Task.FromResult(_products.TryGetValue(key, out var product) ? product : null);
    }

    // TryAdd es atómico: con dos altas simultáneas del mismo Id solo una lo consigue.
    public Task CreateAsync(Product item, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        if (!_products.TryAdd(item.Id, item))
        {
            return Task.FromException(new InvalidOperationException($"Ya existe un producto con Id {item.Id}."));
        }
        return Task.CompletedTask;
    }

    // TryUpdate sustituye solo si nadie lo ha cambiado o borrado entretanto.
    public Task UpdateAsync(Product item, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        if (!_products.TryGetValue(item.Id, out var current) || !_products.TryUpdate(item.Id, item, current))
        {
            return Task.FromException(new KeyNotFoundException($"No existe un producto con Id {item.Id}."));
        }
        return Task.CompletedTask;
    }

    // TryRemove borra de forma atómica y devuelve false si no existía.
    public Task DeleteAsync(Product item, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        if (!_products.TryRemove(item.Id, out _))
        {
            return Task.FromException(new KeyNotFoundException($"No existe un producto con Id {item.Id}."));
        }
        return Task.CompletedTask;
    }
}
