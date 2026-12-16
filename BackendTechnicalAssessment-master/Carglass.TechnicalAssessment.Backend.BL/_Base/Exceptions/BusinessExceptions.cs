namespace Carglass.TechnicalAssessment.Backend.BL.Exceptions;

// El recurso pedido no existe → la Api lo traducirá a 404.
public class NotFoundException : Exception
{
    // ": base(message)" pasa el mensaje al constructor de Exception.
    public NotFoundException(string message) : base(message) { }
}

// Choca con un dato existente (Id o DocNum repetido) → 409.
public class ConflictException : Exception
{
    public ConflictException(string message) : base(message) { }
}

// Los datos no cumplen las reglas de validación → 400.
public class BusinessValidationException : Exception
{
    // Recibe la lista de mensajes de error del validador.
    public BusinessValidationException(IEnumerable<string> errors)
        : base("La petición no cumple los requisitos de validación.")
    {
        Errors = errors.ToList();      // se copia a una lista para que no cambie después
    }

    // Lista de errores, de solo lectura, para devolverla en la respuesta.
    public IReadOnlyList<string> Errors { get; }
}
