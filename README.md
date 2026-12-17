# pruebaTecnica

Prueba técnica Backend .NET para Carglass. Esta rama (`master`) contiene **la entrega original**. El código no se ha modificado; este documento recoge la revisión técnica que se hizo después de la entrega.

| Rama | Contenido |
|---|---|
| `master` | Entrega original. |
| `review` | Corrección de los errores detectados en esta revisión (ver su README). |
| `improvements` | Parte de `review` y añade dos mejoras de diseño: clase base para los AppServices y métodos asíncronos (ver su README). |

El enunciado de la prueba está en [BackendTechnicalAssessment-master/README.md](BackendTechnicalAssessment-master/README.md).

Las rutas de este documento son relativas a `BackendTechnicalAssessment-master/`. Los proyectos se abrevian como `Api`, `BL` (lógica de negocio), `DL` (acceso a datos), `Dtos`, `Entities` y `Tests`.

---

## 1. Estado de la entrega

- La solución compila y los 9 tests unitarios pasan.
- La API se ha probado contra todos los endpoints desde Swagger.

## 2. Cumplimiento de los requisitos

| # | Requisito | Estado | Dónde |
|---|---|---|---|
| R1 | Completar los `TODO` para que el CRUD de clientes funcione | ✅ | `DL/Module`, `ClientIMRepository`, `ClientAppService`, `ClientsController` |
| R2 | `DocNum` único al insertar | ✅ | `ClientAppService.Create()` |
| R3 | Regex de NIF (8 dígitos y una letra) solo si `DocType` es `nif` | ✅ | `ClientDtoValidator` (`Matches(...).When(...)`) |
| R4 | Inversión de dependencias del repositorio en el AppService | ✅ | `ClientAppService` depende de `ICrudRepository<Client>`, registrado en `DL/Module` |
| R5 | Refactor de nombres en `ClientAppService` | ✅ | `theData` → `_clientRepository`, `magicalClassChanger` → `_mapper`, etc. |
| R6 | CRUD de productos igual que el de clientes, con validación de `Id` y `ProductName` | ✅ | `Product`, `ProductDto`, `ProductDtoValidator`, `ProductsRepository`, `ProductAppService`, `ProductsController` |
| R7 | `GET /HealthCheck/KeepAlive` devuelve 200 | ✅ | `HealthCheckController` |
| E6 | Proyecto de tests unitarios del CRUD | ⚠️ Parcial | `Tests/Repositories/ClientIMRepositoryTests`: cubre clientes; faltan los de productos |
| E7 | Inyección genérica de validadores | ❌ | `Dtos/Module` registra cada validador a mano |
| E8 | Comentarios sobre el código mejorable | ❌ | No se entregó; se recoge en este documento |

---

## 3. Errores detectados

Ordenados por impacto. La columna "Corregido en" indica la rama donde está la solución.

En cada error, **Código original** enlaza a las líneas de esta entrega donde está el fallo, y **Ver corrección** abre la comparación de antes y después de ese fichero con la rama `review`.

| # | Problema | Impacto | Corregido en |
|---|---|---|---|
| 1 | El repositorio de clientes ignora el Id enviado | 🔴 Bug funcional | `review` |
| 2 | Validadores registrados a mano (E7) | 🔴 Requisito sin hacer | `review` |
| 3 | Faltan los tests de productos | 🟠 Requisito parcial | `review` |
| 4 | Mensajes, nombres y estructura copiados de clientes | 🟡 Mantenibilidad | `review` |
| 5 | Repositorio en memoria no seguro entre hilos | 🟠 Pérdida de datos con concurrencia | `review` |
| 6 | `DELETE` con el objeto en el body | 🟡 Convención REST | `review` |
| 7 | Todos los errores devuelven 500 con stack trace | 🟠 Expone información interna | `review` |
| 8 | Se puede duplicar el `DocNum` al actualizar | 🟡 Regla de negocio incompleta | `review` |
| 9 | El NIF no valida la letra de control | 🟡 Validación incompleta | `review` |
| 10 | `bin/` y `obj/` versionados | 🟡 Higiene del repositorio | `review` |

### 3.1 El repositorio de clientes ignora el Id enviado

`ClientIMRepository.Create()` asigna `Max(Id) + 1` y sobrescribe el Id que envía el usuario. El CRUD de productos sí lo respeta, así que los dos no se comportan "igual", como pedía el enunciado, y la comprobación de Id duplicado del AppService deja de tener sentido. El test `Create_AssignsNewIdAndAddsClient` validaba ese comportamiento erróneo.

**Solución:** guardar el cliente con el Id recibido y cambiar el test por uno que compruebe que se conserva.

**Código original:** [`ClientIMRepository.Create()`][ms-cimr-create] · [`Create_AssignsNewIdAndAddsClient()`][ms-ctest-create]
**Ver corrección:** [ClientIMRepository][rd-cimr] · [ClientIMRepositoryTests][rd-ctests]

### 3.2 Inyección genérica de validadores

`Dtos/Module` registra cada validador con una línea propia, así que cada validador nuevo obliga a tocar el módulo.

**Solución:** registrar por tipo todo el ensamblado:
```csharp
builder.RegisterAssemblyTypes(Assembly.GetExecutingAssembly())
       .AsClosedTypesOf(typeof(IValidator<>));
```
Al buscar por tipo y no por nombre, es más robusto que el registro de AppServices por sufijo (`Name.EndsWith("AppService")`).

**Código original:** [`Dtos.Module.RegisterValidators()`][ms-dtos-module]
**Ver corrección:** [Dtos/Module][rd-dtos-module]

### 3.3 Tests del CRUD

Las cinco operaciones del CRUD de clientes tienen test, incluidos casos negativos, pero no hay tests de productos.

**Solución:** añadir `ProductRepositoryTests` con el mismo esquema. Como siguientes pasos: tests de los AppServices con un mock del repositorio (Moq; requiere `InternalsVisibleTo`, porque son `internal`) y del validador con `TestValidate()`.

**Código original:** [ClientIMRepositoryTests][ms-ctests]
**Ver corrección:** [ProductRepositoryTests (nuevo)][rd-ptests] · [ClientIMRepositoryTests][rd-ctests]

### 3.4 Mensajes, nombres y estructura

El CRUD de productos se creó a partir del de clientes y quedaron restos:
- `ProductAppService.Update()`: mensaje de error que no corresponde.
- `ProductProfileConverter`: namespace de Clients. AutoMapper lo oculta porque escanea el ensamblado completo.
- `ProductsRepository` / `ProductRepository`: nombre distinto del patrón `ClientIMRepository`. Su `Update()` borra el objeto y añade otro en vez de modificarlo, y si no existe lanza una `InvalidOperationException` con un mensaje poco claro.
- `using` sin uso en `ClientAppService` y en `Product`; `Product` usa namespace con llaves y el resto del proyecto, file-scoped.

**Código original:** [`ProductAppService.Update()`][ms-pas-update] · [`ProductProfileConverter` (namespace)][ms-ppc] · [`ProductsRepository.Update()`][ms-prepo-update] · [`using` en ClientAppService][ms-cas-using] · [`using` en Product][ms-product-using]
**Ver corrección:** [ProductAppService][rd-pas] · [ProductProfileConverter][rd-ppc] · [ProductsRepository → ProductIMRepository][rd-pimr] · [ClientAppService][rd-cas] · [Product][rd-product]

### 3.5 Concurrencia del repositorio en memoria

Los repositorios se registran como `SingleInstance`, así que todas las peticiones comparten la misma colección. `HashSet` no es seguro entre hilos: con peticiones simultáneas se pueden perder datos.

**Solución:** `ConcurrentDictionary` en los dos repositorios (`<int, Client>` y `<long, Product>`) con operaciones atómicas (`TryAdd`, `TryUpdate`, `TryRemove`). La comprobación de `DocNum` del AppService seguiría sin ser atómica; con una base de datos real se resolvería con un índice único.

**Código original:** [`HashSet` en ClientIMRepository][ms-cimr-hashset] · [`HashSet` en ProductsRepository][ms-prepo-hashset] · [registro `SingleInstance` en `DL.Module`][ms-dl-module]
**Ver corrección:** [ClientIMRepository][rd-cimr] · [ProductIMRepository][rd-pimr]

### 3.6 DELETE con el objeto en el body

`DELETE /clients` y `DELETE /products` reciben el objeto entero en el body, aunque solo usan el Id. HTTP no define el significado de un body en `DELETE` y algunos proxies lo descartan.

**Solución:** `[HttpDelete("{id}")]` con el Id en la URL, devolviendo **204 No Content**.

**Código original:** [`ClientsController.Delete()`][ms-cc-delete] · [`ProductsController.Delete()`][ms-pc-delete]
**Ver corrección:** [ClientsController][rd-cc] · [ProductsController][rd-pc]

### 3.7 Manejo de errores y códigos HTTP

Todo se lanza como `throw new Exception(...)`, así que cualquier error llega como **500** con el stack trace, incluido un NIF mal escrito, que es un error del usuario. Además, `GetById` devuelve 204 (`Ok(null)`) en lugar de 404 cuando no existe, y los `POST` devuelven 200 en lugar de 201.

**Solución:**
- Excepciones de dominio en BL: `NotFoundException`, `ConflictException` y `BusinessValidationException`.
- Un middleware en la Api que las traduce a 404, 409 y 400 con `ProblemDetails`. Cualquier otra excepción da 500 con un mensaje genérico y se registra en el log. Así la BL no depende de HTTP.
- `GetById` devuelve 404 y `POST` devuelve 201 con `CreatedAtAction`.

**Código original:** [`ClientAppService.ValidateDto()`][ms-cas-validate] · [`ProductAppService.ValidateDto()`][ms-pas-validate] · [`ClientsController.GetById()`][ms-cc-getbyid] · [`ClientsController.Create()`][ms-cc-create]
**Ver corrección:** [BusinessExceptions (nuevo)][rd-exc] · [ExceptionHandlingMiddleware (nuevo)][rd-mw] · [Program][rd-program] · [ClientAppService][rd-cas] · [ProductAppService][rd-pas] · [ClientsController][rd-cc] · [ProductsController][rd-pc]

### 3.8 DocNum duplicado al actualizar

La comprobación de `DocNum` único solo se hace al crear, así que con un `PUT` se puede asignar a un cliente el documento de otro.

**Solución:** extraer la comprobación a un método y llamarlo en `Create` y en `Update`, excluyendo al propio cliente (`c.Id != client.Id`).

**Código original:** [`ClientAppService.Create()` (sí comprueba)][ms-cas-create] · [`ClientAppService.Update()` (no comprueba)][ms-cas-update]
**Ver corrección:** [ClientAppService][rd-cas]

### 3.9 Letra de control del NIF

La regex cumple el enunciado (formato), pero no valida la letra de control: `número % 23` sobre `"TRWAGMYFPDXBNJZSQVHLCKE"`. Los NIF de ejemplo del cliente inicial y de los tests tenían la letra incorrecta.

**Solución:** regla `Must(HaveValidControlLetter)` tras el formato, con `Cascade(CascadeMode.Stop)`, y corregir los datos de ejemplo.

**Código original:** [regex en `ClientDtoValidator`][ms-cdv]
**Ver corrección:** [ClientDtoValidator][rd-cdv] · [ClientIMRepository][rd-cimr] · [ClientIMRepositoryTests][rd-ctests]

### 3.10 `bin/` y `obj/` versionados

No hay `.gitignore` y hay más de 260 ficheros compilados en el repositorio. Cada compilación los modifica, añade ruido a los diffs e incluye rutas locales de la máquina.

**Solución:** `.gitignore` estándar de .NET (`dotnet new gitignore`) y `git rm -r --cached` de esas carpetas.

**Ver corrección:** [commit con el `.gitignore` y la limpieza de `bin/` y `obj/`][commit-gitignore]

---

## 4. Otras consideraciones de diseño

- **Clave débilmente tipada:** [`GetById(params object[] keyValues)`][ms-icrud] acepta cualquier valor y los errores solo aparecen al ejecutar. Un segundo genérico, `ICrudRepository<TEntity, TKey>`, lo resolvería en compilación.
- **Código repetido en los AppServices:** `ClientAppService` y `ProductAppService` son casi idénticos. Una clase base genérica (patrón Template Method) los reduciría a lo específico de cada entidad. Implementado en `improvements`.
- **Métodos síncronos:** correctos con un repositorio en memoria. Con una base de datos real conviene un flujo asíncrono de punta a punta (`Task`, `async`/`await`, `CancellationToken`). Implementado en `improvements`.
- **Ciclos de vida de la inyección:** son correctos. El repositorio en memoria necesita `SingleInstance` porque guarda los datos, y los AppServices y validadores no tienen estado. Con Entity Framework, el repositorio pasaría a `InstancePerLifetimeScope`.
- **DTO frente a entidad:** separarlos es correcto aunque hoy tengan los mismos campos. Permite añadir campos internos sin exponerlos y evita el *over-posting*.
- **AutoMapper 12.0.1:** tiene vulnerabilidades conocidas (aviso NU1903 al compilar). Actualizarlo exige actualizar también `AutoMapper.Extensions.Microsoft.DependencyInjection`. Alternativas: mapeo manual, Mapster o Mapperly.
- **Versión de .NET:** el proyecto usa `net6.0`, sin soporte desde noviembre de 2024. En `review` se actualiza a `net10.0` ([ver cambio][commit-net10]).

<!-- Enlaces. Código original: commit 2daf329. Correcciones: comparación de 766f267 (mismo código fuente que la entrega, sin bin/obj) con review (9c56baf). -->
[ms-cimr-create]: https://github.com/dawnrock/pruebaTecnica/blob/2daf329da2609481579b354870fd93cbf60759a5/BackendTechnicalAssessment-master/Carglass.TechnicalAssessment.Backend.DL/Repositories/InMemory/Clients/ClientIMRepository.cs#L36-L40
[ms-cimr-hashset]: https://github.com/dawnrock/pruebaTecnica/blob/2daf329da2609481579b354870fd93cbf60759a5/BackendTechnicalAssessment-master/Carglass.TechnicalAssessment.Backend.DL/Repositories/InMemory/Clients/ClientIMRepository.cs#L11
[ms-ctests]: https://github.com/dawnrock/pruebaTecnica/blob/2daf329da2609481579b354870fd93cbf60759a5/BackendTechnicalAssessment-master/Carglass.TechnicalAssessment.Backend.Tests/Repositories/ClientIMRepositoryTests.cs
[ms-ctest-create]: https://github.com/dawnrock/pruebaTecnica/blob/2daf329da2609481579b354870fd93cbf60759a5/BackendTechnicalAssessment-master/Carglass.TechnicalAssessment.Backend.Tests/Repositories/ClientIMRepositoryTests.cs#L60-L70
[ms-dtos-module]: https://github.com/dawnrock/pruebaTecnica/blob/2daf329da2609481579b354870fd93cbf60759a5/BackendTechnicalAssessment-master/Carglass.TechnicalAssessment.Backend.Dtos/Module.cs#L14-L18
[ms-pas-update]: https://github.com/dawnrock/pruebaTecnica/blob/2daf329da2609481579b354870fd93cbf60759a5/BackendTechnicalAssessment-master/Carglass.TechnicalAssessment.Backend.BL/Products/ProductAppService.cs#L51-L62
[ms-pas-validate]: https://github.com/dawnrock/pruebaTecnica/blob/2daf329da2609481579b354870fd93cbf60759a5/BackendTechnicalAssessment-master/Carglass.TechnicalAssessment.Backend.BL/Products/ProductAppService.cs#L75-L83
[ms-ppc]: https://github.com/dawnrock/pruebaTecnica/blob/2daf329da2609481579b354870fd93cbf60759a5/BackendTechnicalAssessment-master/Carglass.TechnicalAssessment.Backend.BL/Products/Converter/ProductProfileConverter.cs#L5
[ms-prepo-update]: https://github.com/dawnrock/pruebaTecnica/blob/2daf329da2609481579b354870fd93cbf60759a5/BackendTechnicalAssessment-master/Carglass.TechnicalAssessment.Backend.DL/Repositories/InMemory/Products/ProductsRepository.cs#L40-L46
[ms-prepo-hashset]: https://github.com/dawnrock/pruebaTecnica/blob/2daf329da2609481579b354870fd93cbf60759a5/BackendTechnicalAssessment-master/Carglass.TechnicalAssessment.Backend.DL/Repositories/InMemory/Products/ProductsRepository.cs#L11
[ms-cas-using]: https://github.com/dawnrock/pruebaTecnica/blob/2daf329da2609481579b354870fd93cbf60759a5/BackendTechnicalAssessment-master/Carglass.TechnicalAssessment.Backend.BL/Clients/ClientAppService.cs#L6
[ms-product-using]: https://github.com/dawnrock/pruebaTecnica/blob/2daf329da2609481579b354870fd93cbf60759a5/BackendTechnicalAssessment-master/Carglass.TechnicalAssessment.Backend.Entities/Products/Product.cs#L1
[ms-dl-module]: https://github.com/dawnrock/pruebaTecnica/blob/2daf329da2609481579b354870fd93cbf60759a5/BackendTechnicalAssessment-master/Carglass.TechnicalAssessment.Backend.DL/Module.cs#L14-L23
[ms-cc-delete]: https://github.com/dawnrock/pruebaTecnica/blob/2daf329da2609481579b354870fd93cbf60759a5/BackendTechnicalAssessment-master/Carglass.TechnicalAssessment.Backend.Api/Controllers/ClientsController.cs#L45-L50
[ms-pc-delete]: https://github.com/dawnrock/pruebaTecnica/blob/2daf329da2609481579b354870fd93cbf60759a5/BackendTechnicalAssessment-master/Carglass.TechnicalAssessment.Backend.Api/Controllers/ProductsController.cs#L45-L50
[ms-cc-getbyid]: https://github.com/dawnrock/pruebaTecnica/blob/2daf329da2609481579b354870fd93cbf60759a5/BackendTechnicalAssessment-master/Carglass.TechnicalAssessment.Backend.Api/Controllers/ClientsController.cs#L24-L29
[ms-cc-create]: https://github.com/dawnrock/pruebaTecnica/blob/2daf329da2609481579b354870fd93cbf60759a5/BackendTechnicalAssessment-master/Carglass.TechnicalAssessment.Backend.Api/Controllers/ClientsController.cs#L31-L36
[ms-cas-validate]: https://github.com/dawnrock/pruebaTecnica/blob/2daf329da2609481579b354870fd93cbf60759a5/BackendTechnicalAssessment-master/Carglass.TechnicalAssessment.Backend.BL/Clients/ClientAppService.cs#L81-L89
[ms-cas-create]: https://github.com/dawnrock/pruebaTecnica/blob/2daf329da2609481579b354870fd93cbf60759a5/BackendTechnicalAssessment-master/Carglass.TechnicalAssessment.Backend.BL/Clients/ClientAppService.cs#L38-L55
[ms-cas-update]: https://github.com/dawnrock/pruebaTecnica/blob/2daf329da2609481579b354870fd93cbf60759a5/BackendTechnicalAssessment-master/Carglass.TechnicalAssessment.Backend.BL/Clients/ClientAppService.cs#L57-L68
[ms-cdv]: https://github.com/dawnrock/pruebaTecnica/blob/2daf329da2609481579b354870fd93cbf60759a5/BackendTechnicalAssessment-master/Carglass.TechnicalAssessment.Backend.Dtos/Clients/ClientDtoValidator.cs#L32
[ms-icrud]: https://github.com/dawnrock/pruebaTecnica/blob/2daf329da2609481579b354870fd93cbf60759a5/BackendTechnicalAssessment-master/Carglass.TechnicalAssessment.Backend.DL/Repositories/_Base/Interfaces/ICrudRepository.cs#L6
[commit-gitignore]: https://github.com/dawnrock/pruebaTecnica/commit/766f267002d20d0c4dce7d0127128dd7e08116eb
[commit-net10]: https://github.com/dawnrock/pruebaTecnica/commit/7cd7001
[rd-cimr]: https://github.com/dawnrock/pruebaTecnica/compare/766f267002d20d0c4dce7d0127128dd7e08116eb...9c56baf6dded7d64be613255cc4c139b81936337#diff-38dc5b85bd869276a8d9faf46e97fa57e8d9c6ec04fee93254cf8fcc33f8195f
[rd-pimr]: https://github.com/dawnrock/pruebaTecnica/compare/766f267002d20d0c4dce7d0127128dd7e08116eb...9c56baf6dded7d64be613255cc4c139b81936337#diff-1de19d665562f0aedc6798bd43af45c72d94f676fba798c966edff6f6b5232ad
[rd-ctests]: https://github.com/dawnrock/pruebaTecnica/compare/766f267002d20d0c4dce7d0127128dd7e08116eb...9c56baf6dded7d64be613255cc4c139b81936337#diff-8a31ae5340c862e7eb99a954df1b712715be56465d213550b2babf610bbb2ba6
[rd-ptests]: https://github.com/dawnrock/pruebaTecnica/compare/766f267002d20d0c4dce7d0127128dd7e08116eb...9c56baf6dded7d64be613255cc4c139b81936337#diff-8a03f9c2c7aeb3eaa8b299e233d2b294040d5ddb20e8dd7840f140b47e19eb03
[rd-dtos-module]: https://github.com/dawnrock/pruebaTecnica/compare/766f267002d20d0c4dce7d0127128dd7e08116eb...9c56baf6dded7d64be613255cc4c139b81936337#diff-7c4e7df53d0a0f7d6ad118819c800f633e0d33b2cfd5211ebb6d75e5b81400c0
[rd-pas]: https://github.com/dawnrock/pruebaTecnica/compare/766f267002d20d0c4dce7d0127128dd7e08116eb...9c56baf6dded7d64be613255cc4c139b81936337#diff-94801ab12d1eb18e1ee806492706d554f060c7d716fd9d46cad0c7a942e5496c
[rd-cas]: https://github.com/dawnrock/pruebaTecnica/compare/766f267002d20d0c4dce7d0127128dd7e08116eb...9c56baf6dded7d64be613255cc4c139b81936337#diff-c2c5839e01ab0534306c5f2318dd261d2430bd19c7940dcda71f32f9bfdee12c
[rd-ppc]: https://github.com/dawnrock/pruebaTecnica/compare/766f267002d20d0c4dce7d0127128dd7e08116eb...9c56baf6dded7d64be613255cc4c139b81936337#diff-c58fcf36e7ac0de2d2865079da4f115e55cacd347a14243ffe4efdd1a6e9c50f
[rd-product]: https://github.com/dawnrock/pruebaTecnica/compare/766f267002d20d0c4dce7d0127128dd7e08116eb...9c56baf6dded7d64be613255cc4c139b81936337#diff-91a37d6b1fdbcb0cabf0e1dccf8d4e625f8bdc15f96c52e64e71d807df08ca03
[rd-cc]: https://github.com/dawnrock/pruebaTecnica/compare/766f267002d20d0c4dce7d0127128dd7e08116eb...9c56baf6dded7d64be613255cc4c139b81936337#diff-af09d7b09e432cff4dfe718f85aa577061a7a2848a461ebfb1c48926affde5a4
[rd-pc]: https://github.com/dawnrock/pruebaTecnica/compare/766f267002d20d0c4dce7d0127128dd7e08116eb...9c56baf6dded7d64be613255cc4c139b81936337#diff-2828d9e4278bc277b3d81a0a67c0bda1a2deda409c8b81cf12d2f8d35899c556
[rd-exc]: https://github.com/dawnrock/pruebaTecnica/compare/766f267002d20d0c4dce7d0127128dd7e08116eb...9c56baf6dded7d64be613255cc4c139b81936337#diff-f3f0e937b68134d5a67e9790161f69543fcf8a3919ed9bfa12e4a9debe8f019c
[rd-mw]: https://github.com/dawnrock/pruebaTecnica/compare/766f267002d20d0c4dce7d0127128dd7e08116eb...9c56baf6dded7d64be613255cc4c139b81936337#diff-efa39295bde13bcfbfee1d0613ba7e12e1f64858534a3711ffbd54137d470fa5
[rd-program]: https://github.com/dawnrock/pruebaTecnica/compare/766f267002d20d0c4dce7d0127128dd7e08116eb...9c56baf6dded7d64be613255cc4c139b81936337#diff-b95e975b32fb3538f2d88b99c892284edba7605dd1cc373734e9aca82dfd5535
[rd-cdv]: https://github.com/dawnrock/pruebaTecnica/compare/766f267002d20d0c4dce7d0127128dd7e08116eb...9c56baf6dded7d64be613255cc4c139b81936337#diff-77ef598a25a4ac5358d4f4c0ef0810640e3ef168afb185292759f83c3a6e1fa8
