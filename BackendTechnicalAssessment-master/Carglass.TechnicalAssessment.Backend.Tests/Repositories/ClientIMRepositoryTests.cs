using Carglass.TechnicalAssessment.Backend.DL.Repositories;
using Carglass.TechnicalAssessment.Backend.Entities;
using FluentAssertions;

namespace Carglass.TechnicalAssessment.Backend.Tests.Repositories;

public class ClientIMRepositoryTests
{
    private readonly ClientIMRepository _sut = new();

    private static Client NewClient(int id = 0) => new()
    {
        Id = id,
        DocType = "nif",
        DocNum = "99887766P",
        Email = "test@sample.com",
        GivenName = "Test",
        FamilyName1 = "User",
        Phone = "600600600"
    };

    // GetAll

    [Fact]
    public void GetAll_ReturnsSeededClient()
    {
        var result = _sut.GetAll();

        result.Should().ContainSingle(x => x.Id == 1);
    }

    [Fact]
    public void GetAll_ReturnsCopy_ModifyingItDoesNotAffectRepository()
    {
        var result = _sut.GetAll().ToList();
        result.Clear();

        _sut.GetAll().Should().HaveCount(1);
    }

    // GetById

    [Fact]
    public void GetById_ExistingId_ReturnsClient()
    {
        var result = _sut.GetById(1);

        result.Should().NotBeNull();
        result!.GivenName.Should().Be("Enriqueta");
    }

    [Fact]
    public void GetById_NonExistingId_ReturnsNull()
    {
        _sut.GetById(999).Should().BeNull();
    }

    // Create

    // Test que verifica el REQUISITO: el Id enviado se conserva.
    [Fact]
    public void Create_KeepsProvidedIdAndAddsClient()
    {
        // Arrange: cliente de prueba con un Id concreto, el 5.
        var client = NewClient(id: 5);

        // Act: se da de alta.
        _sut.Create(client);

        // Assert: hay 2 clientes (el inicial + el nuevo)...
        _sut.GetAll().Should().HaveCount(2);
        // ...se encuentra por el Id que enviamos...
        _sut.GetById(5).Should().NotBeNull();
        // ...y es el cliente correcto (mismo DocNum que el de NewClient).
        _sut.GetById(5)!.DocNum.Should().Be("99887766P");
    }

    // Update

    [Fact]
    public void Update_ExistingClient_ChangesProperties()
    {
        var updated = NewClient(id: 1);
        updated.Email = "nuevo@sample.com";

        _sut.Update(updated);

        _sut.GetById(1)!.Email.Should().Be("nuevo@sample.com");
    }

    [Fact]
    public void Update_NonExistingClient_Throws()
    {
        var act = () => _sut.Update(NewClient(id: 999));

        act.Should().Throw<KeyNotFoundException>();
    }

    // Delete

    [Fact]
    public void Delete_ExistingClient_RemovesIt()
    {
        var existing = _sut.GetById(1)!;

        _sut.Delete(existing);

        _sut.GetAll().Should().BeEmpty();
    }

    [Fact]
    public void Delete_NonExistingClient_Throws()
    {
        var act = () => _sut.Delete(NewClient(id: 999));

        act.Should().Throw<KeyNotFoundException>();
    }
}