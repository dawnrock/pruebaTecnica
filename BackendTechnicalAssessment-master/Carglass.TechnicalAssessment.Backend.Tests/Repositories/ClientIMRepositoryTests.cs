using Carglass.TechnicalAssessment.Backend.DL.Repositories;
using Carglass.TechnicalAssessment.Backend.Entities;
using FluentAssertions;

namespace Carglass.TechnicalAssessment.Backend.Tests.Repositories;

// Tests asíncronos: xUnit admite métodos "async Task" y espera a que terminen.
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
    public async Task GetAll_ReturnsSeededClient()
    {
        var result = await _sut.GetAllAsync();

        result.Should().ContainSingle(x => x.Id == 1);
    }

    [Fact]
    public async Task GetAll_ReturnsCopy_ModifyingItDoesNotAffectRepository()
    {
        var result = (await _sut.GetAllAsync()).ToList();
        result.Clear();

        (await _sut.GetAllAsync()).Should().HaveCount(1);
    }

    // GetById

    [Fact]
    public async Task GetById_ExistingId_ReturnsClient()
    {
        var result = await _sut.GetByIdAsync(1);

        result.Should().NotBeNull();
        result!.GivenName.Should().Be("Enriqueta");
    }

    [Fact]
    public async Task GetById_NonExistingId_ReturnsNull()
    {
        (await _sut.GetByIdAsync(999)).Should().BeNull();
    }

    // Create

    // Test que verifica el REQUISITO: el Id enviado se conserva.
    [Fact]
    public async Task Create_KeepsProvidedIdAndAddsClient()
    {
        // Arrange: cliente de prueba con un Id concreto, el 5.
        var client = NewClient(id: 5);

        // Act: se da de alta.
        await _sut.CreateAsync(client);

        // Assert: hay 2 clientes (el inicial + el nuevo)...
        (await _sut.GetAllAsync()).Should().HaveCount(2);
        // ...se encuentra por el Id que enviamos y es el cliente correcto.
        var created = await _sut.GetByIdAsync(5);
        created.Should().NotBeNull();
        created!.DocNum.Should().Be("99887766P");
    }

    // Update

    [Fact]
    public async Task Update_ExistingClient_ChangesProperties()
    {
        var updated = NewClient(id: 1);
        updated.Email = "nuevo@sample.com";

        await _sut.UpdateAsync(updated);

        (await _sut.GetByIdAsync(1))!.Email.Should().Be("nuevo@sample.com");
    }

    [Fact]
    public async Task Update_NonExistingClient_Throws()
    {
        var act = () => _sut.UpdateAsync(NewClient(id: 999));

        await act.Should().ThrowAsync<KeyNotFoundException>();
    }

    // Delete

    [Fact]
    public async Task Delete_ExistingClient_RemovesIt()
    {
        var existing = (await _sut.GetByIdAsync(1))!;

        await _sut.DeleteAsync(existing);

        (await _sut.GetAllAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task Delete_NonExistingClient_Throws()
    {
        var act = () => _sut.DeleteAsync(NewClient(id: 999));

        await act.Should().ThrowAsync<KeyNotFoundException>();
    }
}
