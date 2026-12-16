namespace Carglass.TechnicalAssessment.Backend.DL.Repositories;

// Contrato asíncrono: con una base de datos real cada operación es E/S,
// y el CancellationToken permite abandonarla si el cliente cierra la conexión.
public interface ICrudRepository<TEntity>
{
    Task<IEnumerable<TEntity>> GetAllAsync(CancellationToken ct = default);
    Task<TEntity?> GetByIdAsync(object id, CancellationToken ct = default);

    Task CreateAsync(TEntity item, CancellationToken ct = default);
    Task UpdateAsync(TEntity item, CancellationToken ct = default);
    Task DeleteAsync(TEntity item, CancellationToken ct = default);
}
