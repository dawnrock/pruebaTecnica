using System.Collections.Concurrent;
using Carglass.TechnicalAssessment.Backend.Entities;

namespace Carglass.TechnicalAssessment.Backend.DL.Repositories;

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
    public IEnumerable<Client> GetAll()
    {
        return _clients.Values.ToList();
    }

    // Acceso directo por clave, sin recorrer la colección.
    public Client? GetById(params object[] keyValues)
    {
        var id = Convert.ToInt32(keyValues[0]);
        return _clients.TryGetValue(id, out var client) ? client : null;
    }

    // TryAdd es atómico: con dos altas simultáneas del mismo Id solo una lo consigue.
    public void Create(Client item)
    {
        if (!_clients.TryAdd(item.Id, item))
        {
            throw new InvalidOperationException($"Ya existe un cliente con Id {item.Id}.");
        }
    }

    // TryUpdate sustituye solo si nadie lo ha cambiado o borrado entretanto.
    public void Update(Client item)
    {
        if (!_clients.TryGetValue(item.Id, out var current) || !_clients.TryUpdate(item.Id, item, current))
        {
            throw new KeyNotFoundException($"No existe un cliente con Id {item.Id}.");
        }
    }

    // TryRemove borra de forma atómica y devuelve false si no existía.
    public void Delete(Client item)
    {
        if (!_clients.TryRemove(item.Id, out _))
        {
            throw new KeyNotFoundException($"No existe un cliente con Id {item.Id}.");
        }
    }
}
