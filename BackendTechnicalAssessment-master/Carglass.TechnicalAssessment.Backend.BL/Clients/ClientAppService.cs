using AutoMapper;
using Carglass.TechnicalAssessment.Backend.BL.Exceptions;
using Carglass.TechnicalAssessment.Backend.DL.Repositories;
using Carglass.TechnicalAssessment.Backend.Dtos;
using Carglass.TechnicalAssessment.Backend.Entities;
using FluentValidation;

namespace Carglass.TechnicalAssessment.Backend.BL;

// El CRUD lo hereda de CrudAppServiceBase; aquí solo va la regla propia de clientes.
internal class ClientAppService : CrudAppServiceBase<ClientDto, Client>, IClientAppService
{
    public ClientAppService(
        ICrudRepository<Client> clientRepository,
        IMapper mapper,
        IValidator<ClientDto> validator)
        : base(clientRepository, mapper, validator)
    {
    }

    protected override string EntityName => "cliente";

    protected override object GetKey(ClientDto dto) => dto.Id;

    // El DocNum debe ser único tanto al crear como al actualizar.
    protected override void OnBeforeCreate(ClientDto dto) => EnsureDocNumIsUnique(dto);
    protected override void OnBeforeUpdate(ClientDto dto) => EnsureDocNumIsUnique(dto);

    private void EnsureDocNumIsUnique(ClientDto client)
    {
        var docNumInUse = Repository.GetAll().Any(c =>
            // Excluye al propio cliente: en Update se encontraría a sí mismo.
            c.Id != client.Id &&
            string.Equals(c.DocNum, client.DocNum, StringComparison.OrdinalIgnoreCase));

        if (docNumInUse)
        {
            throw new ConflictException("Ya existe un cliente con este número de documento");
        }
    }
}
