# pruebaTecnica

Prueba técnica Backend .NET para Carglass. Esta rama (`improvements`) parte de `review` y añade **dos mejoras de diseño que no pedía el enunciado**. Van en una rama aparte porque son cambios grandes respecto a la revisión.

| Rama | Contenido |
|---|---|
| `master` | Entrega original, con la revisión técnica en su README. El código no se ha modificado. |
| `review` | Corrección de los errores detectados en la revisión (puntos 0 a 9, ver su README). |
| `improvements` | Todo lo de `review` más los puntos 10 (`c789f1a`) y 11 (`d3ef733`). |

Estado: compila sin errores, pasan los 17 tests y la API devuelve 200/201/204/400/404/409 según el caso. El comportamiento visible desde Swagger es el mismo que en `review`; lo que cambia es la estructura interna.

El enunciado de la prueba está en [BackendTechnicalAssessment-master/README.md](BackendTechnicalAssessment-master/README.md).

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
  - Ganchos opcionales `OnBeforeCreate` / `OnBeforeUpdate`.
- **ClientAppService** sobrescribe los dos ganchos para llamar a `EnsureDocNumIsUnique()` (punto 8).
- **ProductAppService** queda en unas pocas líneas: constructor, `EntityName` y `GetKey`.
- No hace falta tocar Autofac: la base es abstracta y su nombre no termina en "AppService", así que `RegisterApplicationServices` no la registra.

Commit: `c789f1a` (rama `improvements`).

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

Commit: `d3ef733` (rama `improvements`).
