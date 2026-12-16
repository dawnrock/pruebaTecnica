using FluentValidation;

namespace Carglass.TechnicalAssessment.Backend.Dtos;

public class ClientDtoValidator : AbstractValidator<ClientDto>
{
    // Constantes con nombre en vez de "textos mágicos" repartidos por el código.
    private const string NifDocType = "nif";
    // Tabla oficial de letras del NIF: la posición = número % 23.
    private const string NifControlLetters = "TRWAGMYFPDXBNJZSQVHLCKE";

    public ClientDtoValidator()
    {
        RuleFor(x => x.Id)
            .NotEqual(default(int))
            .WithMessage("El Id del cliente es necesario.");

        RuleFor(x => x.DocType)
            .NotEmpty()
            .WithMessage("El tipo de documento es necesario.")
            .MaximumLength(25)
            .WithMessage("El tipo de documento tiene una longitud máxima de 25 caracteres.");

        RuleFor(x => x.DocNum)
            .NotEmpty()
            .WithMessage("El número de documento es necesario.")
            .MaximumLength(12)
            .WithMessage("El número de documento tiene una longitud máxima de 12 caracteres.");

        RuleFor(x => x.Email)
            .NotEmpty()
            .WithMessage("El email es necesario.")
            .EmailAddress()
            .WithMessage("El email no cumple el formato adecuado.");

        // ✅ Bloque When: TODAS las reglas de dentro se aplican solo si el documento es NIF.
        //    No hace falta repetir el .When(...) en cada regla.
        When(x => IsNif(x.DocType), () =>
        {
            RuleFor(x => x.DocNum)
                // Cascade(Stop): si una regla falla, no se ejecutan las siguientes.
                // Así "1234" da un solo error (formato) y no también "letra incorrecta".
                .Cascade(CascadeMode.Stop)
                // 1.º el formato: 8 dígitos + 1 letra.
                .Matches(@"^\d{8}[A-Za-z]$")
                .WithMessage("El NIF debe tener 8 dígitos seguidos de una letra.")
                // 2.º la letra de control, con un método propio (Must = "debe cumplir").
                .Must(HaveValidControlLetter)
                .WithMessage("La letra del NIF no es correcta.");
        });
    }

    // ¿El tipo de documento es NIF? Trim() quita espacios (" nif " también vale)
    // y ?. evita error si DocType es null.
    private static bool IsNif(string docType) =>
        string.Equals(docType?.Trim(), NifDocType, StringComparison.OrdinalIgnoreCase);

    // Devuelve true si la letra coincide con la calculada.
    private static bool HaveValidControlLetter(string docNum)
    {

        if (docNum is null)
        {
            return true;
        }

        // docNum[..8] = los 8 primeros caracteres (sintaxis de rangos, como Substring(0, 8)).
        // Es seguro: si llega aquí, Matches ya garantizó 8 dígitos + 1 letra.
        var number = int.Parse(docNum[..8]);

        // Letra esperada: resto de dividir entre 23 → posición en la tabla.
        // Ejemplo: 12345678 % 23 = 14 → 'Z'.
        var expectedLetter = NifControlLetters[number % 23];

        // Compara con el 9.º carácter pasado a mayúscula (acepta "12345678z").
        return char.ToUpperInvariant(docNum[8]) == expectedLetter;
    }
}
