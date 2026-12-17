# pruebaTecnica

Prueba técnica Backend .NET para Carglass. Esta rama (`improvements`) parte de `review` y añade **dos mejoras de diseño que no pedía el enunciado**. Van en una rama aparte porque son cambios grandes respecto a la revisión.

| Rama | Contenido |
|---|---|
| `master` | Entrega original, con la revisión técnica en su README. El código no se ha modificado. |
| `review` | Corrección de los errores detectados en la revisión (puntos 0 a 9, ver su README). |
| `improvements` | Todo lo de `review` más los puntos 10 y 11. |

Estado: compila sin errores, pasan los 17 tests y la API devuelve 200/201/204/400/404/409 según el caso. El comportamiento visible desde Swagger es el mismo que en `review`; lo que cambia es la estructura interna.

El enunciado de la prueba está en [BackendTechnicalAssessment-master/README.md](BackendTechnicalAssessment-master/README.md).

En cada punto, **Código** enlaza a las líneas exactas tal como quedan en esta rama, y **Ver cambio** abre la comparación de antes y después de ese fichero respecto a `review`.

---

## 10. ClientAppService y ProductAppService repiten el mismo código

Ficheros añadidos: BL/\_Base/**CrudAppServiceBase** (clase base genérica con el CRUD común)
Ficheros corregidos: BL/Clients/**ClientAppService**, BL/Products/**ProductAppService**

Resumen: **ClientAppService** y **ProductAppService** repiten el constructor, GetAll, GetById, Create, Update, Delete y ValidateDto. Solo cambian el tipo y la palabra "cliente" / "producto".

Resultado: He creado la clase base abstracta **CrudAppServiceBase\<TDto, TEntity\>** con el patrón **Template Method**:
- La base implementa el CRUD completo: comprobar si existe (409 / 404), validar (400), mapear con AutoMapper y llamar al repositorio.
- Las hijas solo definen lo suyo:
  - `EntityName`: "cliente" o "producto", para los mensajes.
  - `GetKey(dto)`: devuelve el Id.
  - Ganchos opcionales `OnBeforeCreate` / `OnBeforeUpdate` (en su versión asíncrona tras el punto 11).
- **ClientAppService** sobrescribe los dos ganchos para llamar a `EnsureDocNumIsUnique()` (punto 8).
- **ProductAppService** queda en unas pocas líneas: constructor, `EntityName` y `GetKey`.
- No hace falta tocar Autofac: la base es abstracta y su nombre no termina en "AppService", así que `RegisterApplicationServices` no la registra.

**Código:** [CrudAppServiceBase][im-base] ([miembros abstractos y ganchos][im-base-hooks], [`CreateAsync()`][im-base-create]) · [ClientAppService (ganchos)][im-cas-hooks] · [ProductAppService][im-pas]
**Ver cambio:** [CrudAppServiceBase][id-base] · [ClientAppService][id-cas] · [ProductAppService][id-pas]

## 11. Métodos síncronos frente a asíncronos

Ficheros corregidos:
- DL/Repositories/\_Base/Interfaces/**ICrudRepository**
- DL/Repositories/InMemory/Clients/**ClientIMRepository**
- DL/Repositories/InMemory/Products/**ProductIMRepository**
- BL/\_Base/Interfaces/**ICrudAppService**
- BL/\_Base/**CrudAppServiceBase**
- BL/Clients/**ClientAppService**
- Api/Controllers/**ClientsController**
- Api/Controllers/**ProductsController**
- Tests/Repositories/**ClientIMRepositoryTests**
- Tests/Repositories/**ProductRepositoryTests**

Resumen: Con una base de datos real, cada consulta tarda milisegundos en ir y volver por la red, y durante ese tiempo el hilo quedaría bloqueado. Con muchas peticiones simultáneas, el servidor se quedaría sin hilos libres.

Resultado:
- **Interfaces** (`ICrudRepository`, `ICrudAppService`):
  - Todos los métodos devuelven `Task` / `Task<T>`, llevan el sufijo `Async` y reciben un `CancellationToken ct = default`.
  - `GetByIdAsync` recibe un único `object id`, en lugar de `params object[]`, porque `params` tiene que ir el último y no es compatible con el `CancellationToken`.
- **Repositorios en memoria**: no hay E/S real, así que no usan `async`. Devuelven tareas ya completadas: `Task.FromResult(...)`, `Task.CompletedTask`, y `Task.FromException(...)` para los errores. Al principio llaman a `ct.ThrowIfCancellationRequested()`.
- **CrudAppServiceBase / ClientAppService**:
  - Usan `async`/`await` en todos los métodos y pasan el `ct` al repositorio.
  - La validación usa `_validator.ValidateAsync(dto, ct)`.
  - Los ganchos pasan a `OnBeforeCreateAsync` / `OnBeforeUpdateAsync`.
- **Controllers**:
  - Las acciones son `async Task<IActionResult>` y reciben un `CancellationToken`, que ASP.NET rellena con el de la petición: si el cliente cierra la conexión, se cancela.
  - Las acciones **no** llevan sufijo `Async`. ASP.NET quita ese sufijo del nombre de la acción, y `CreatedAtAction(nameof(GetByIdAsync))` no encontraría la ruta.
- **Tests**: pasan a `async Task` con `await`. Las excepciones se comprueban con `await act.Should().ThrowAsync<...>()`.

**Código:**
- Interfaces: [ICrudRepository][im-icrud] · [ICrudAppService][im-icas]
- Repositorios: [`ClientIMRepository.GetAllAsync()`][im-cimr-getall] · [`ClientIMRepository.CreateAsync()`][im-cimr-create] · [ProductIMRepository][im-pimr]
- AppServices: [`CrudAppServiceBase.ValidateAsync()`][im-base-validate] · [`ClientAppService.EnsureDocNumIsUniqueAsync()`][im-cas-docnum]
- Controllers: [`ClientsController.Create()`][im-cc-create] · [ProductsController][im-pc]
- Tests: [`Update_NonExistingClient_Throws()`][im-ctest-throws] · [ProductRepositoryTests][im-ptests]

**Ver cambio:** [ICrudRepository][id-icrud] · [ICrudAppService][id-icas] · [ClientIMRepository][id-cimr] · [ProductIMRepository][id-pimr] · [CrudAppServiceBase][id-base] · [ClientAppService][id-cas] · [ClientsController][id-cc] · [ProductsController][id-pc] · [ClientIMRepositoryTests][id-ctests] · [ProductRepositoryTests][id-ptests]

<!-- Enlaces. Código: commit 232cee9. Cambios: comparación con review (9c56baf). -->
[im-base]: https://github.com/dawnrock/pruebaTecnica/blob/232cee92e001eeb80149f5d0d3ef7bd5b47d3fa7/BackendTechnicalAssessment-master/Carglass.TechnicalAssessment.Backend.BL/_Base/CrudAppServiceBase.cs
[im-base-hooks]: https://github.com/dawnrock/pruebaTecnica/blob/232cee92e001eeb80149f5d0d3ef7bd5b47d3fa7/BackendTechnicalAssessment-master/Carglass.TechnicalAssessment.Backend.BL/_Base/CrudAppServiceBase.cs#L26-L34
[im-base-create]: https://github.com/dawnrock/pruebaTecnica/blob/232cee92e001eeb80149f5d0d3ef7bd5b47d3fa7/BackendTechnicalAssessment-master/Carglass.TechnicalAssessment.Backend.BL/_Base/CrudAppServiceBase.cs#L48-L59
[im-base-validate]: https://github.com/dawnrock/pruebaTecnica/blob/232cee92e001eeb80149f5d0d3ef7bd5b47d3fa7/BackendTechnicalAssessment-master/Carglass.TechnicalAssessment.Backend.BL/_Base/CrudAppServiceBase.cs#L82-L89
[im-cas-hooks]: https://github.com/dawnrock/pruebaTecnica/blob/232cee92e001eeb80149f5d0d3ef7bd5b47d3fa7/BackendTechnicalAssessment-master/Carglass.TechnicalAssessment.Backend.BL/Clients/ClientAppService.cs#L25-L27
[im-cas-docnum]: https://github.com/dawnrock/pruebaTecnica/blob/232cee92e001eeb80149f5d0d3ef7bd5b47d3fa7/BackendTechnicalAssessment-master/Carglass.TechnicalAssessment.Backend.BL/Clients/ClientAppService.cs#L29-L41
[im-pas]: https://github.com/dawnrock/pruebaTecnica/blob/232cee92e001eeb80149f5d0d3ef7bd5b47d3fa7/BackendTechnicalAssessment-master/Carglass.TechnicalAssessment.Backend.BL/Products/ProductAppService.cs
[im-icrud]: https://github.com/dawnrock/pruebaTecnica/blob/232cee92e001eeb80149f5d0d3ef7bd5b47d3fa7/BackendTechnicalAssessment-master/Carglass.TechnicalAssessment.Backend.DL/Repositories/_Base/Interfaces/ICrudRepository.cs
[im-icas]: https://github.com/dawnrock/pruebaTecnica/blob/232cee92e001eeb80149f5d0d3ef7bd5b47d3fa7/BackendTechnicalAssessment-master/Carglass.TechnicalAssessment.Backend.BL/_Base/Interfaces/ICrudAppService.cs
[im-cimr-getall]: https://github.com/dawnrock/pruebaTecnica/blob/232cee92e001eeb80149f5d0d3ef7bd5b47d3fa7/BackendTechnicalAssessment-master/Carglass.TechnicalAssessment.Backend.DL/Repositories/InMemory/Clients/ClientIMRepository.cs#L30-L34
[im-cimr-create]: https://github.com/dawnrock/pruebaTecnica/blob/232cee92e001eeb80149f5d0d3ef7bd5b47d3fa7/BackendTechnicalAssessment-master/Carglass.TechnicalAssessment.Backend.DL/Repositories/InMemory/Clients/ClientIMRepository.cs#L45-L53
[im-pimr]: https://github.com/dawnrock/pruebaTecnica/blob/232cee92e001eeb80149f5d0d3ef7bd5b47d3fa7/BackendTechnicalAssessment-master/Carglass.TechnicalAssessment.Backend.DL/Repositories/InMemory/Products/ProductIMRepository.cs
[im-cc-create]: https://github.com/dawnrock/pruebaTecnica/blob/232cee92e001eeb80149f5d0d3ef7bd5b47d3fa7/BackendTechnicalAssessment-master/Carglass.TechnicalAssessment.Backend.Api/Controllers/ClientsController.cs#L35-L40
[im-pc]: https://github.com/dawnrock/pruebaTecnica/blob/232cee92e001eeb80149f5d0d3ef7bd5b47d3fa7/BackendTechnicalAssessment-master/Carglass.TechnicalAssessment.Backend.Api/Controllers/ProductsController.cs
[im-ctest-throws]: https://github.com/dawnrock/pruebaTecnica/blob/232cee92e001eeb80149f5d0d3ef7bd5b47d3fa7/BackendTechnicalAssessment-master/Carglass.TechnicalAssessment.Backend.Tests/Repositories/ClientIMRepositoryTests.cs#L92-L98
[im-ptests]: https://github.com/dawnrock/pruebaTecnica/blob/232cee92e001eeb80149f5d0d3ef7bd5b47d3fa7/BackendTechnicalAssessment-master/Carglass.TechnicalAssessment.Backend.Tests/Repositories/ProductRepositoryTests.cs
[id-base]: https://github.com/dawnrock/pruebaTecnica/compare/9c56baf6dded7d64be613255cc4c139b81936337...232cee92e001eeb80149f5d0d3ef7bd5b47d3fa7#diff-9cc798baf6580a76c3d9a987830505624ca104a0c4071102a19d11fdc0059e40
[id-cas]: https://github.com/dawnrock/pruebaTecnica/compare/9c56baf6dded7d64be613255cc4c139b81936337...232cee92e001eeb80149f5d0d3ef7bd5b47d3fa7#diff-c2c5839e01ab0534306c5f2318dd261d2430bd19c7940dcda71f32f9bfdee12c
[id-pas]: https://github.com/dawnrock/pruebaTecnica/compare/9c56baf6dded7d64be613255cc4c139b81936337...232cee92e001eeb80149f5d0d3ef7bd5b47d3fa7#diff-94801ab12d1eb18e1ee806492706d554f060c7d716fd9d46cad0c7a942e5496c
[id-icrud]: https://github.com/dawnrock/pruebaTecnica/compare/9c56baf6dded7d64be613255cc4c139b81936337...232cee92e001eeb80149f5d0d3ef7bd5b47d3fa7#diff-5d1e0bf0ee545298c628b6698e83cb8dd9503bfb04bfadffa30e2d225178bdb9
[id-icas]: https://github.com/dawnrock/pruebaTecnica/compare/9c56baf6dded7d64be613255cc4c139b81936337...232cee92e001eeb80149f5d0d3ef7bd5b47d3fa7#diff-0b60b7fa18a6e7dff24626b91b62180bf0eccfa7e9ba1df49a08424516dd4b23
[id-cimr]: https://github.com/dawnrock/pruebaTecnica/compare/9c56baf6dded7d64be613255cc4c139b81936337...232cee92e001eeb80149f5d0d3ef7bd5b47d3fa7#diff-38dc5b85bd869276a8d9faf46e97fa57e8d9c6ec04fee93254cf8fcc33f8195f
[id-pimr]: https://github.com/dawnrock/pruebaTecnica/compare/9c56baf6dded7d64be613255cc4c139b81936337...232cee92e001eeb80149f5d0d3ef7bd5b47d3fa7#diff-1de19d665562f0aedc6798bd43af45c72d94f676fba798c966edff6f6b5232ad
[id-cc]: https://github.com/dawnrock/pruebaTecnica/compare/9c56baf6dded7d64be613255cc4c139b81936337...232cee92e001eeb80149f5d0d3ef7bd5b47d3fa7#diff-af09d7b09e432cff4dfe718f85aa577061a7a2848a461ebfb1c48926affde5a4
[id-pc]: https://github.com/dawnrock/pruebaTecnica/compare/9c56baf6dded7d64be613255cc4c139b81936337...232cee92e001eeb80149f5d0d3ef7bd5b47d3fa7#diff-2828d9e4278bc277b3d81a0a67c0bda1a2deda409c8b81cf12d2f8d35899c556
[id-ctests]: https://github.com/dawnrock/pruebaTecnica/compare/9c56baf6dded7d64be613255cc4c139b81936337...232cee92e001eeb80149f5d0d3ef7bd5b47d3fa7#diff-8a31ae5340c862e7eb99a954df1b712715be56465d213550b2babf610bbb2ba6
[id-ptests]: https://github.com/dawnrock/pruebaTecnica/compare/9c56baf6dded7d64be613255cc4c139b81936337...232cee92e001eeb80149f5d0d3ef7bd5b47d3fa7#diff-8a03f9c2c7aeb3eaa8b299e233d2b294040d5ddb20e8dd7840f140b47e19eb03
