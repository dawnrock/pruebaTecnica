using System.Collections.Concurrent;
using Carglass.TechnicalAssessment.Backend.Entities;

namespace Carglass.TechnicalAssessment.Backend.DL.Repositories;

// En memoria no hay E/S real: se devuelven tareas ya completadas
// (Task.FromResult / Task.CompletedTask) para cumplir el contrato asíncrono.
public class ClientIMRepository : ICrudRepository<Client>
{
    // Diccionario seguro entre hilos: clave = Id, valor = cliente.
    // El repositorio es SingleInstance, así que varias peticiones lo usan a la vez.
    private readonly ConcurrentDictionary<int, Client> _clients = new();

    public ClientIMRepository()
    {
        var seedClient = new Client
        {
            Id = 1,
            DocType = "nif",
            DocNum = "11223344B",
            Email = "eromani@sample.com",
            GivenName = "Enriqueta",
            FamilyName1 = "Romani",
            Phone = "668668668"
        };
        _clients.TryAdd(seedClient.Id, seedClient);
    }

    // Copia de los valores: quien la reciba no puede alterar la colección interna.
    public Task<IEnumerable<Client>> GetAllAsync(CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult<IEnumerable<Client>>(_clients.Values.ToList());
    }

    // Acceso directo por clave, sin recorrer la colección.
    public Task<Client?> GetByIdAsync(object id, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        var key = Convert.ToInt32(id);
        return Task.FromResult(_clients.TryGetValue(key, out var client) ? client : null);
    }

    // TryAdd es atómico: con dos altas simultáneas del mismo Id solo una lo consigue.
    public Task CreateAsync(Client item, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        if (!_clients.TryAdd(item.Id, item))
        {
            return Task.FromException(new InvalidOperationException($"Ya existe un cliente con Id {item.Id}."));
        }
        return Task.CompletedTask;
    }

    // TryUpdate sustituye solo si nadie lo ha cambiado o borrado entretanto.
    public Task UpdateAsync(Client item, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        if (!_clients.TryGetValue(item.Id, out var current) || !_clients.TryUpdate(item.Id, item, current))
        {
            return Task.FromException(new KeyNotFoundException($"No existe un cliente con Id {item.Id}."));
        }
        return Task.CompletedTask;
    }

    // TryRemove borra de forma atómica y devuelve false si no existía.
    public Task DeleteAsync(Client item, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        if (!_clients.TryRemove(item.Id, out _))
        {
            return Task.FromException(new KeyNotFoundException($"No existe un cliente con Id {item.Id}."));
        }
        return Task.CompletedTask;
    }
}
