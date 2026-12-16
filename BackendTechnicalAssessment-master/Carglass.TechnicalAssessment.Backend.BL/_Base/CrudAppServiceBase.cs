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
    protected virtual void OnBeforeCreate(TDto dto) { }
    protected virtual void OnBeforeUpdate(TDto dto) { }

    public IEnumerable<TDto> GetAll()
    {
        return Mapper.Map<IEnumerable<TDto>>(Repository.GetAll());
    }

    public TDto GetById(params object[] keyValues)
    {
        return Mapper.Map<TDto>(Repository.GetById(keyValues));
    }

    public void Create(TDto dto)
    {
        if (Repository.GetById(GetKey(dto)) is not null)
        {
            throw new ConflictException($"Ya existe un {EntityName} con este Id");
        }

        Validate(dto);
        OnBeforeCreate(dto);

        Repository.Create(Mapper.Map<TEntity>(dto));
    }

    public void Update(TDto dto)
    {
        if (Repository.GetById(GetKey(dto)) is null)
        {
            throw new NotFoundException($"No existe ningún {EntityName} con este Id");
        }

        Validate(dto);
        OnBeforeUpdate(dto);

        Repository.Update(Mapper.Map<TEntity>(dto));
    }

    public void Delete(TDto dto)
    {
        var entity = Repository.GetById(GetKey(dto))
            ?? throw new NotFoundException($"El {EntityName} no existe");

        Repository.Delete(entity);
    }

    private void Validate(TDto dto)
    {
        var result = _validator.Validate(dto);
        if (!result.IsValid)
        {
            throw new BusinessValidationException(result.Errors.Select(e => e.ErrorMessage));
        }
    }
}
