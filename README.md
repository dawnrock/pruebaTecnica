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

| # | Problema | Impacto | Corregido en |
|---|---|---|---|
| 1 | El repositorio de clientes ignora el Id enviado | 🔴 Bug funcional | `review` |
| 2 | Validadores registrados a mano (E7) | 🔴 Requisito sin hacer | `review` |
| 3 | Faltan los tests de productos | 🟠 Requisito parcial | `review` |
| 4 | Mensajes, nombres y estructura copiados de clientes | 🟡 Mantenibilidad | `review` |
| 5 | Repositorio en memoria no seguro entre hilos | 🟠 Pérdida de datos con concurrencia | `review` |
| 6 | `DELETE` con el objeto en el body | 🟡 Convención REST | `review` (clientes) |
| 7 | Todos los errores devuelven 500 con stack trace | 🟠 Expone información interna | `review` |
| 8 | Se puede duplicar el `DocNum` al actualizar | 🟡 Regla de negocio incompleta | `review` |
| 9 | El NIF no valida la letra de control | 🟡 Validación incompleta | `review` |
| 10 | `bin/` y `obj/` versionados | 🟡 Higiene del repositorio | `review` |

### 3.1 El repositorio de clientes ignora el Id enviado

`ClientIMRepository.Create()` asigna `Max(Id) + 1` y sobrescribe el Id que envía el usuario. El CRUD de productos sí lo respeta, así que los dos no se comportan "igual", como pedía el enunciado, y la comprobación de Id duplicado del AppService deja de tener sentido. El test `Create_AssignsNewIdAndAddsClient` validaba ese comportamiento erróneo.

**Solución:** guardar el cliente con el Id recibido y cambiar el test por uno que compruebe que se conserva.

### 3.2 Inyección genérica de validadores

`Dtos/Module` registra cada validador con una línea propia, así que cada validador nuevo obliga a tocar el módulo.

**Solución:** registrar por tipo todo el ensamblado:
```csharp
builder.RegisterAssemblyTypes(Assembly.GetExecutingAssembly())
       .AsClosedTypesOf(typeof(IValidator<>));
```
Al buscar por tipo y no por nombre, es más robusto que el registro de AppServices por sufijo (`Name.EndsWith("AppService")`).

### 3.3 Tests del CRUD

Las cinco operaciones del CRUD de clientes tienen test, incluidos casos negativos, pero no hay tests de productos.

**Solución:** añadir `ProductRepositoryTests` con el mismo esquema. Como siguientes pasos: tests de los AppServices con un mock del repositorio (Moq; requiere `InternalsVisibleTo`, porque son `internal`) y del validador con `TestValidate()`.

### 3.4 Mensajes, nombres y estructura

El CRUD de productos se creó a partir del de clientes y quedaron restos:
- `ProductAppService.Update()`: mensaje de error que no corresponde.
- `ProductProfileConverter`: namespace de Clients. AutoMapper lo oculta porque escanea el ensamblado completo.
- `ProductsRepository` / `ProductRepository`: nombre distinto del patrón `ClientIMRepository`. Su `Update()` borra el objeto y añade otro en vez de modificarlo, y si no existe lanza una `InvalidOperationException` con un mensaje poco claro.
- `using` sin uso en `ClientAppService` y en `Product`; `Product` usa namespace con llaves y el resto del proyecto, file-scoped.

### 3.5 Concurrencia del repositorio en memoria

Los repositorios se registran como `SingleInstance`, así que todas las peticiones comparten la misma colección. `HashSet` no es seguro entre hilos: con peticiones simultáneas se pueden perder datos.

**Solución:** `ConcurrentDictionary<int, Client>` con operaciones atómicas (`TryAdd`, `TryUpdate`, `TryRemove`). La comprobación de `DocNum` del AppService seguiría sin ser atómica; con una base de datos real se resolvería con un índice único.

### 3.6 DELETE con el objeto en el body

`DELETE /clients` recibe el cliente entero en el body, aunque solo usa el Id. HTTP no define el significado de un body en `DELETE` y algunos proxies lo descartan.

**Solución:** `[HttpDelete("{id}")]` con el Id en la URL, devolviendo **204 No Content**.

### 3.7 Manejo de errores y códigos HTTP

Todo se lanza como `throw new Exception(...)`, así que cualquier error llega como **500** con el stack trace, incluido un NIF mal escrito, que es un error del usuario. Además, `GetById` devuelve 204 (`Ok(null)`) en lugar de 404 cuando no existe, y los `POST` devuelven 200 en lugar de 201.

**Solución:**
- Excepciones de dominio en BL: `NotFoundException`, `ConflictException` y `BusinessValidationException`.
- Un middleware en la Api que las traduce a 404, 409 y 400 con `ProblemDetails`. Cualquier otra excepción da 500 con un mensaje genérico y se registra en el log. Así la BL no depende de HTTP.
- `GetById` devuelve 404 y `POST` devuelve 201 con `CreatedAtAction`.

### 3.8 DocNum duplicado al actualizar

La comprobación de `DocNum` único solo se hace al crear, así que con un `PUT` se puede asignar a un cliente el documento de otro.

**Solución:** extraer la comprobación a un método y llamarlo en `Create` y en `Update`, excluyendo al propio cliente (`c.Id != client.Id`).

### 3.9 Letra de control del NIF

La regex cumple el enunciado (formato), pero no valida la letra de control: `número % 23` sobre `"TRWAGMYFPDXBNJZSQVHLCKE"`. Los NIF de ejemplo del cliente inicial y de los tests tenían la letra incorrecta.

**Solución:** regla `Must(HaveValidControlLetter)` tras el formato, con `Cascade(CascadeMode.Stop)`, y corregir los datos de ejemplo.

### 3.10 `bin/` y `obj/` versionados

No hay `.gitignore` y hay más de 260 ficheros compilados en el repositorio. Cada compilación los modifica, añade ruido a los diffs e incluye rutas locales de la máquina.

**Solución:** `.gitignore` estándar de .NET (`dotnet new gitignore`) y `git rm -r --cached` de esas carpetas.

---

## 4. Otras consideraciones de diseño

- **Clave débilmente tipada:** `GetById(params object[] keyValues)` acepta cualquier valor y los errores solo aparecen al ejecutar. Un segundo genérico, `ICrudRepository<TEntity, TKey>`, lo resolvería en compilación.
- **Código repetido en los AppServices:** `ClientAppService` y `ProductAppService` son casi idénticos. Una clase base genérica (patrón Template Method) los reduciría a lo específico de cada entidad. Implementado en `improvements`.
- **Métodos síncronos:** correctos con un repositorio en memoria. Con una base de datos real conviene un flujo asíncrono de punta a punta (`Task`, `async`/`await`, `CancellationToken`). Implementado en `improvements`.
- **Ciclos de vida de la inyección:** son correctos. El repositorio en memoria necesita `SingleInstance` porque guarda los datos, y los AppServices y validadores no tienen estado. Con Entity Framework, el repositorio pasaría a `InstancePerLifetimeScope`.
- **DTO frente a entidad:** separarlos es correcto aunque hoy tengan los mismos campos. Permite añadir campos internos sin exponerlos y evita el *over-posting*.
- **AutoMapper 12.0.1:** tiene vulnerabilidades conocidas (aviso NU1903 al compilar). Actualizarlo exige actualizar también `AutoMapper.Extensions.Microsoft.DependencyInjection`. Alternativas: mapeo manual, Mapster o Mapperly.
- **Versión de .NET:** el proyecto usa `net6.0`, sin soporte desde noviembre de 2024. En `review` se actualiza a `net10.0`.
