// ✅ File-scoped namespace (C# 10), como el resto; sin using sobrante.
namespace Carglass.TechnicalAssessment.Backend.Entities;

public class Product
{
    public long Id { get; set; }                                // identificador
    public string ProductName { get; set; } = string.Empty;    // nombre
    public int ProductType { get; set; }                        // tipo de producto
    public long NumTerminal { get; set; }                       // número de terminal
    public string SoldAt { get; set; } = string.Empty;         // fecha de venta
}
