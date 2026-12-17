using Carglass.TechnicalAssessment.Backend.DL.Repositories;   // ProductIMRepository
using Carglass.TechnicalAssessment.Backend.Entities;          // Product
using FluentAssertions;                                       // .Should()...

namespace Carglass.TechnicalAssessment.Backend.Tests.Repositories;

// Tests asíncronos: xUnit admite métodos "async Task" y espera a que terminen.
public class ProductRepositoryTests
{
    // Id del producto que el repositorio crea en su constructor.
    private const long SeededId = 1111111;

    // "System Under Test": instancia nueva por cada test
    private readonly ProductIMRepository _sut = new();

    // Método auxiliar que fabrica un producto de prueba con el Id indicado.
    private static Product NewProduct(long id) => new()
    {
        Id = id,
        ProductName = "Luna trasera",
        ProductType = 10,
        NumTerminal = 911911911,
        SoldAt = "2024-05-01 10:00:00"
    };

    // READ (todos)
    [Fact]
    public async Task GetAll_ReturnsSeededProduct()
    {
        (await _sut.GetAllAsync()).Should().ContainSingle(x => x.Id == SeededId);
    }

    // READ (uno)
    [Fact]
    public async Task GetById_ExistingId_ReturnsProduct()
    {
        var result = await _sut.GetByIdAsync(SeededId);

        result.Should().NotBeNull();
        result!.ProductName.Should().Be("Cristal ventanilla delantera");   // '!' indica "no es null"
    }

    // READ (uno): un Id inexistente devuelve null (no lanza excepción).
    [Fact]
    public async Task GetById_NonExistingId_ReturnsNull()
    {
        (await _sut.GetByIdAsync(999L)).Should().BeNull();
    }

    // CREATE: se añade y CONSERVA el Id enviado.
    [Fact]
    public async Task Create_KeepsProvidedIdAndAddsProduct()
    {
        await _sut.CreateAsync(NewProduct(5));

        (await _sut.GetAllAsync()).Should().HaveCount(2);
        (await _sut.GetByIdAsync(5L)).Should().NotBeNull();
    }

    // UPDATE: modifica un producto existente.
    [Fact]
    public async Task Update_ExistingProduct_ChangesProperties()
    {
        var updated = NewProduct(SeededId);
        updated.ProductName = "Cristal modificado";

        await _sut.UpdateAsync(updated);

        (await _sut.GetByIdAsync(SeededId))!.ProductName.Should().Be("Cristal modificado");
    }

    // UPDATE: si no existe, lanza excepción (SingleOrDefault + null → KeyNotFoundException).
    [Fact]
    public async Task Update_NonExistingProduct_Throws()
    {
        var act = () => _sut.UpdateAsync(NewProduct(999));     // se guarda la acción sin ejecutarla

        await act.Should().ThrowAsync<KeyNotFoundException>();  // FluentAssertions la ejecuta y verifica
    }

    // DELETE: elimina un producto existente.
    [Fact]
    public async Task Delete_ExistingProduct_RemovesIt()
    {
        await _sut.DeleteAsync((await _sut.GetByIdAsync(SeededId))!);

        (await _sut.GetAllAsync()).Should().BeEmpty();
    }

    // DELETE: si no existe, lanza excepción (TryRemove devuelve false → KeyNotFoundException).
    [Fact]
    public async Task Delete_NonExistingProduct_Throws()
    {
        var act = () => _sut.DeleteAsync(NewProduct(999));

        await act.Should().ThrowAsync<KeyNotFoundException>();
    }
}
