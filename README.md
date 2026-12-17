# pruebaTecnica

Prueba técnica Backend .NET para Carglass. Esta rama (`review`) contiene **las correcciones de los errores detectados en la revisión técnica** de la entrega original (`master`).

El enunciado de la prueba está en [BackendTechnicalAssessment-master/README.md](BackendTechnicalAssessment-master/README.md).

## Ramas

| Rama | Contenido |
|---|---|
| `master` | Entrega original, con la revisión técnica en su README. El código no se ha modificado. |
| `review` | Puntos 1 a 9 y otros cambios del entorno. Commits `766f267`, `7cd7001` y `f24d7ae`. |
| `improvements` | Sale de `review` y añade los puntos 10 (`c789f1a`) y 11 (`d3ef733`). |

En `review` e `improvements`: compila sin errores, pasan los 17 tests y la API devuelve 200/201/204/400/404/409 según el caso.

---

## 0. Otros cambios en `review` (entorno)

Ficheros añadidos: **.gitignore** (plantilla de .NET)
Ficheros corregidos: los 6 **.csproj**
Ficheros eliminados: Tests/**UnitTest1.cs**, carpetas `bin/` y `obj/` del repositorio

Resultado:
- He añadido un `.gitignore` de .NET y he dejado de versionar `bin/` y `obj/`, que se subieron por error en la entrega.
- Los proyectos pasan de `net6.0` (sin soporte desde noviembre de 2024) a `net10.0`.
- He eliminado `UnitTest1.cs`, el test vacío que genera la plantilla.
- AutoMapper 12.0.1 tiene vulnerabilidades conocidas (aviso NU1903 al compilar). No se ha actualizado porque `AutoMapper.Extensions.Microsoft.DependencyInjection 12.0.1` exige esa versión (sale el error NU1107). Para quitarlo habría que actualizar los dos paquetes a la vez.

---

## 1. El repositorio ignora el Id del cliente

Ficheros corregidos: DL/Repositories/InMemory/Clients/**ClientIMRepository**, Tests/Repositories/**ClientIMRepositoryTests**

Resumen: Al crear los tests en el commit final añadí por error la asignación automática del Id (`Max + 1`) en el método `Create()` de **ClientIMRepository**. Así el CRUD de clientes y el de productos quedaron distintos, porque el de productos sí respeta el Id. Además, el test **Create_AssignsNewIdAndAddsClient** comprobaba ese comportamiento erróneo.

Resultado: En la revisión he revertido el método `Create()` de **ClientIMRepository** y he sustituido el test por **Create_KeepsProvidedIdAndAddsClient()**, que comprueba que se conserva el Id enviado.

## 2. Inyección de dependencias genérica de validadores

Ficheros corregidos: Dtos/**Module**

Resumen: No se implementó en la entrega original; cada validador se registraba a mano.

Resultado: En la revisión he cambiado el método **RegisterValidators()** de **Dtos.Module**. Ahora usa `builder.RegisterAssemblyTypes(Assembly.GetExecutingAssembly()).AsClosedTypesOf(typeof(IValidator<>))`, que recorre todas las clases del ensamblado Dtos y registra las que implementan `IValidator<T>`. Así no hace falta añadir una línea por cada validador nuevo.

Nota: al buscar por tipo y no por nombre es más robusto que `RegisterApplicationServices`, que usa `Name.EndsWith("AppService")`.

Opcionalmente, se podría aplicar lo mismo en **DL.Module**, porque `RegisterRepositories()` tiene el mismo caso.

## 3. Tests del CRUD incompletos: faltaban los de productos

Ficheros añadidos: Tests/Repositories/**ProductRepositoryTests** (8 tests)
Ficheros corregidos: Tests/Repositories/**ClientIMRepositoryTests**

Resultado:
- He creado **ProductRepositoryTests** con los tests del CRUD de productos: GetAll, GetById (existe / no existe), Create, Update (existe / no existe) y Delete (existe / no existe).
- Ajustes para que compilen y pasen después de los demás cambios:
  - La clase se llama **ProductIMRepository** (punto 4), no `ProductRepository`.
  - `Update_NonExistingProduct_Throws` espera `KeyNotFoundException`, porque `Update()` ya no usa `Single()` (punto 4).
  - En `Create_KeepsProvidedIdAndAddsClient`, el DocNum esperado es `99887766P` (punto 9).
  - `Delete_NonExistingProduct_Throws` espera `KeyNotFoundException`, igual que en clientes (punto 5).
- He añadido `Delete_NonExistingClient_Throws`, para que clientes y productos tengan los mismos casos de prueba.
- Resultado: 17 tests en verde.

Siguientes pasos: tests de los AppServices con Moq (requiere `InternalsVisibleTo` en BL, porque son `internal`) y del validador con `TestValidate()`.

## 4. Mensajes, nombres y estructura erróneos no detectados

Ficheros corregidos: BL/Products/**ProductAppService**, BL/Clients/**ClientAppService**, BL/Products/Converter/**ProductProfileConverter**, DL/Repositories/InMemory/Products/**ProductsRepository → ProductIMRepository**, DL/**Module**, Entities/Products/**Product**

Resumen: Creé el CRUD de productos copiando los ficheros de clientes y quedaron restos sin cambiar.

Resultado:
- **ProductAppService**: el mensaje de la excepción de `Update()` ahora es el correcto ("No existe ningún producto con este Id").
- **ClientAppService**: he eliminado el `using System.Text.RegularExpressions`, que no se usaba.
- **ProductProfileConverter**: el namespace apuntaba por error al de Clients y ahora es `...BL.Products.Converter`. AutoMapper ocultaba el fallo porque escanea el ensamblado completo.
- **ProductsRepository**: el fichero y la clase pasan a llamarse **ProductIMRepository**, igual que **ClientIMRepository**. También he corregido `Update()`: antes borraba el objeto y añadía otro, y con `Single()` lanzaba una `InvalidOperationException` con un mensaje poco claro. Ahora usa `SingleOrDefault()`, lanza `KeyNotFoundException` con un mensaje claro si no existe y modifica las propiedades del objeto existente, igual que en clientes. El resto del repositorio se alinea con clientes en el punto 5.
- **DL/Module**: actualizado el registro con el nuevo nombre de la clase, `builder.RegisterType<ProductIMRepository>()`.
- **Product**: he eliminado `using System.Text.Json.Serialization;`, que no se usaba. El namespace pasa de llaves a "file-scoped namespace", como en el resto del proyecto.

---

## Mejoras no detectadas en la entrega

## 5. Concurrencia del repositorio en memoria

Ficheros corregidos: DL/Repositories/InMemory/Clients/**ClientIMRepository**, DL/Repositories/InMemory/Products/**ProductIMRepository**

Resumen: Los dos repositorios están registrados como `SingleInstance`, así que todas las peticiones comparten la misma colección, y `HashSet` no es seguro entre hilos. Con peticiones simultáneas se pueden perder datos o duplicar Ids.

Resultado:
- **ClientIMRepository** y **ProductIMRepository** guardan los datos en un `ConcurrentDictionary`, seguro entre hilos. La clave es el Id: `int` en clientes y `long` en productos.
- Las operaciones son atómicas:
  - `GetById()` usa `TryGetValue`: acceso directo por clave, sin recorrer la colección.
  - `Create()` usa `TryAdd`: con dos altas simultáneas del mismo Id solo entra una; la otra lanza `InvalidOperationException`.
  - `Update()` usa `TryGetValue` + `TryUpdate`: solo sustituye si nadie lo ha cambiado o borrado entretanto; si no existe, `KeyNotFoundException`.
  - `Delete()` usa `TryRemove`; si no existe, `KeyNotFoundException`.
- `GetAll()` devuelve una copia (`Values.ToList()`), así que quien la recibe no puede alterar la colección interna.

Así los dos CRUD se comportan igual, como pide el enunciado.

Nota: la comprobación de DocNum duplicado del AppService no es atómica; con una base de datos real se resolvería con un índice único.

## 6. DELETE con el objeto en el body

Ficheros corregidos: Api/Controllers/**ClientsController**, Api/Controllers/**ProductsController**

Resumen: Si `Delete` recibe los datos en el body, se salta la convención REST: el recurso se identifica solo por la URL. Además, algunos clientes HTTP y proxies descartan el body de un DELETE.

Resultado: En los dos controllers el método pasa a `[HttpDelete("{id}")]` y recibe el `id` de la ruta: `DELETE /clients/{id}` y `DELETE /products/{id}`. Devuelve **204 No Content** en lugar de 200, y **404** si no existe.

## 7. Manejo de errores y códigos HTTP

Ficheros añadidos: BL/\_Base/Exceptions/**BusinessExceptions.cs**, Api/Middlewares/**ExceptionHandlingMiddleware.cs**
Ficheros corregidos: BL/Clients/**ClientAppService**, BL/Products/**ProductAppService**, Api/**Program**, Api/Controllers/**ClientsController**, Api/Controllers/**ProductsController**

Resumen: El código original usaba `throw new Exception` para todo, así que cualquier error llegaba como 500 con el stack trace, incluso un NIF mal escrito, que es culpa del usuario. Además, `GetById` devolvía 204 (`Ok(null)`) en lugar de 404 cuando no existía, y los POST devolvían 200 en lugar de 201 Created.

Resultado:
- He añadido excepciones de dominio:
  - `NotFoundException`.
  - `ConflictException`.
  - `BusinessValidationException`, que lleva la lista de errores del validador.
- Los dos AppServices las usan en lugar de `Exception`:
  - Id repetido o DocNum repetido → `ConflictException`.
  - No existe → `NotFoundException`.
  - Validación → `BusinessValidationException`.
- **ExceptionHandlingMiddleware**, registrado en **Program**, las traduce a 400, 404 y 409 con `ProblemDetails`. En validación añade el campo `errors`. Cualquier otra excepción da 500 con un mensaje genérico y se registra en el log, sin exponer el detalle interno. Así la BL no sabe nada de HTTP.
- Controllers:
  - `GetById` devuelve **404** si no existe.
  - `POST` devuelve **201 Created** con `CreatedAtAction(nameof(GetById), new { id = dto.Id }, dto)`, que añade la cabecera `Location`.
- La carpeta se llamaba `_Base/Excpetions` (errata) y ahora es `_Base/Exceptions`.

## 8. DocNum duplicado al modificar (Update)

Ficheros corregidos: BL/Clients/**ClientAppService**

Resumen: La regla tenía un hueco: con un PUT se podía asignar a un cliente el DocNum de otro.

Resultado: He creado el método privado **EnsureDocNumIsUnique()** y lo llamo tanto en `Create()` como en `Update()`.
- Excluye al propio cliente (`c.Id != client.Id`). Sin esto, en `Update` se encontraría a sí mismo y no se podría, por ejemplo, cambiar el email manteniendo el DocNum.
- Compara sin distinguir mayúsculas (`OrdinalIgnoreCase`).
- Lanza `ConflictException` → 409.
- He eliminado la comprobación antigua que estaba escrita directamente en `Create()`, porque quedaba duplicada.

## 9. La regex valida el formato del DNI, pero no la letra de control

Ficheros corregidos: Dtos/Clients/**ClientDtoValidator**, DL/Repositories/InMemory/Clients/**ClientIMRepository**, Tests/Repositories/**ClientIMRepositoryTests**

Resumen: La regex `^\d{8}[A-Za-z]$` valida el formato que pedía el enunciado (8 dígitos y una letra), y solo cuando el DocType es nif, con un `When`. No valida la letra de control, que es `número % 23` sobre la tabla `"TRWAGMYFPDXBNJZSQVHLCKE"`. Además, los DNIs de ejemplo del cliente inicial (**ClientIMRepository**) y del cliente de prueba (**ClientIMRepositoryTests**) tenían la letra de control incorrecta.

Resultado:
- He creado los métodos **IsNif()** y **HaveValidControlLetter()**. Dentro de `When(IsNif)` se aplica `Cascade(CascadeMode.Stop)`: primero el formato y, solo si es correcto, la letra de control (mensaje "La letra del NIF no es correcta.").
- DNIs corregidos:
  - Cliente inicial: `11223344B` (11223344 % 23 = 11 → B).
  - Cliente de prueba: `99887766P` (99887766 % 23 = 8 → P).


---

## Mejoras extra

Los puntos 10 (`CrudAppServiceBase`) y 11 (métodos asíncronos) son cambios grandes que no pedía el enunciado. Están en la rama `improvements`, creada a partir de esta, y se explican en su README.
