using AutoMapper;
using Carglass.TechnicalAssessment.Backend.DL.Repositories;
using Carglass.TechnicalAssessment.Backend.Dtos;
using Carglass.TechnicalAssessment.Backend.Entities;
using FluentValidation;

namespace Carglass.TechnicalAssessment.Backend.BL;

// Productos no tiene reglas extra: todo el CRUD viene de CrudAppServiceBase.
internal class ProductAppService : CrudAppServiceBase<ProductDto, Product>, IProductAppService
{
    public ProductAppService(
        ICrudRepository<Product> productRepository,
        IMapper mapper,
        IValidator<ProductDto> validator)
        : base(productRepository, mapper, validator)
    {
    }

    protected override string EntityName => "producto";

    protected override object GetKey(ProductDto dto) => dto.Id;
}
