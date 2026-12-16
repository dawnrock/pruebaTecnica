namespace Carglass.TechnicalAssessment.Backend.BL;

public interface ICrudAppService<TDto>
{
    Task<IEnumerable<TDto>> GetAllAsync(CancellationToken ct = default);
    Task<TDto?> GetByIdAsync(object id, CancellationToken ct = default);

    Task CreateAsync(TDto item, CancellationToken ct = default);
    Task UpdateAsync(TDto item, CancellationToken ct = default);
    Task DeleteAsync(TDto item, CancellationToken ct = default);
}
