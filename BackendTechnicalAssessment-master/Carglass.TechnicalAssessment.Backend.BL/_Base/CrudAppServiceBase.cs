using AutoMapper;
using Carglass.TechnicalAssessment.Backend.BL.Exceptions;
using Carglass.TechnicalAssessment.Backend.DL.Repositories;
using FluentValidation;

namespace Carglass.TechnicalAssessment.Backend.BL;

// Patrón Template Method: la base implementa el CRUD completo (existencia, validación,
// mapeo y llamada al repositorio) y las clases hijas solo aportan lo específico.
internal abstract class CrudAppServiceBase<TDto, TEntity> : ICrudAppService<TDto>
{
    protected readonly ICrudRepository<TEntity> Repository;
    protected readonly IMapper Mapper;
    private readonly IValidator<TDto> _validator;

    protected CrudAppServiceBase(
        ICrudRepository<TEntity> repository,
        IMapper mapper,
        IValidator<TDto> validator)
    {
        Repository = repository ?? throw new ArgumentNullException(nameof(repository));
        Mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        _validator = validator ?? throw new ArgumentNullException(nameof(validator));
    }

    // Nombre de la entidad para los mensajes ("cliente", "producto").
    protected abstract string EntityName { get; }

    // Clave del DTO (Id), para buscar en el repositorio.
    protected abstract object GetKey(TDto dto);

    // Ganchos opcionales: reglas de negocio extra antes de crear/actualizar.
    protected virtual Task OnBeforeCreateAsync(TDto dto, CancellationToken ct) => Task.CompletedTask;
    protected virtual Task OnBeforeUpdateAsync(TDto dto, CancellationToken ct) => Task.CompletedTask;

    public async Task<IEnumerable<TDto>> GetAllAsync(CancellationToken ct = default)
    {
        var entities = await Repository.GetAllAsync(ct);
        return Mapper.Map<IEnumerable<TDto>>(entities);
    }

    public async Task<TDto?> GetByIdAsync(object id, CancellationToken ct = default)
    {
        var entity = await Repository.GetByIdAsync(id, ct);
        return Mapper.Map<TDto>(entity);
    }

    public async Task CreateAsync(TDto dto, CancellationToken ct = default)
    {
        if (await Repository.GetByIdAsync(GetKey(dto), ct) is not null)
        {
            throw new ConflictException($"Ya existe un {EntityName} con este Id");
        }

        await ValidateAsync(dto, ct);
        await OnBeforeCreateAsync(dto, ct);

        await Repository.CreateAsync(Mapper.Map<TEntity>(dto), ct);
    }

    public async Task UpdateAsync(TDto dto, CancellationToken ct = default)
    {
        if (await Repository.GetByIdAsync(GetKey(dto), ct) is null)
        {
            throw new NotFoundException($"No existe ningún {EntityName} con este Id");
        }

        await ValidateAsync(dto, ct);
        await OnBeforeUpdateAsync(dto, ct);

        await Repository.UpdateAsync(Mapper.Map<TEntity>(dto), ct);
    }

    public async Task DeleteAsync(TDto dto, CancellationToken ct = default)
    {
        var entity = await Repository.GetByIdAsync(GetKey(dto), ct)
            ?? throw new NotFoundException($"El {EntityName} no existe");

        await Repository.DeleteAsync(entity, ct);
    }

    private async Task ValidateAsync(TDto dto, CancellationToken ct)
    {
        var result = await _validator.ValidateAsync(dto, ct);
        if (!result.IsValid)
        {
            throw new BusinessValidationException(result.Errors.Select(e => e.ErrorMessage));
        }
    }
}
