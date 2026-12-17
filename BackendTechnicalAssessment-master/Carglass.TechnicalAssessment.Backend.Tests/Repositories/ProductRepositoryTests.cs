using Carglass.TechnicalAssessment.Backend.DL.Repositories;   // ProductIMRepository
using Carglass.TechnicalAssessment.Backend.Entities;          // Product
using FluentAssertions;                                       // .Should()...

namespace Carglass.TechnicalAssessment.Backend.Tests.Repositories;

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
    public void GetAll_ReturnsSeededProduct()
    {
        _sut.GetAll().Should().ContainSingle(x => x.Id == SeededId);
    }

    // READ (uno)
    [Fact]
    public void GetById_ExistingId_ReturnsProduct()
    {
        var result = _sut.GetById(SeededId);

        result.Should().NotBeNull();
        result!.ProductName.Should().Be("Cristal ventanilla delantera");   // '!' indica "no es null"
    }

    // READ (uno): un Id inexistente devuelve null (no lanza excepción).
    [Fact]
    public void GetById_NonExistingId_ReturnsNull()
    {
        _sut.GetById(999L).Should().BeNull();
    }

    // CREATE: se añade y CONSERVA el Id enviado.
    [Fact]
    public void Create_KeepsProvidedIdAndAddsProduct()
    {
        _sut.Create(NewProduct(5));

        _sut.GetAll().Should().HaveCount(2);
        _sut.GetById(5L).Should().NotBeNull();
    }

    // UPDATE: modifica un producto existente.
    [Fact]
    public void Update_ExistingProduct_ChangesProperties()
    {
        var updated = NewProduct(SeededId);
        updated.ProductName = "Cristal modificado";

        _sut.Update(updated);

        _sut.GetById(SeededId)!.ProductName.Should().Be("Cristal modificado");
    }

    // UPDATE: si no existe, lanza excepción (SingleOrDefault + null → KeyNotFoundException).
    [Fact]
    public void Update_NonExistingProduct_Throws()
    {
        var act = () => _sut.Update(NewProduct(999));     // se guarda la acción sin ejecutarla

        act.Should().Throw<KeyNotFoundException>();       // FluentAssertions la ejecuta y verifica
    }

    // DELETE: elimina un producto existente.
    [Fact]
    public void Delete_ExistingProduct_RemovesIt()
    {
        _sut.Delete(_sut.GetById(SeededId)!);

        _sut.GetAll().Should().BeEmpty();
    }

    // DELETE: si no existe, lanza excepción (TryRemove devuelve false → KeyNotFoundException).
    [Fact]
    public void Delete_NonExistingProduct_Throws()
    {
        var act = () => _sut.Delete(NewProduct(999));

        act.Should().Throw<KeyNotFoundException>();
    }
}
