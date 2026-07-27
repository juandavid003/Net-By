# Gestión y Distribución de Ítems de Trabajo

Prueba práctica — Juan Ramírez. Backend en **C# / .NET 8** (compatible con Visual
Studio 2022), compuesto por **dos microservicios independientes**:

| Microservicio      | Puerto (perfil `http`) | Responsabilidad                                                            |
|---------------------|------------------------|-----------------------------------------------------------------------------|
| `UsersService`      | `http://localhost:5101`| Gestión de usuarios: registro de referencia y seguimiento de su carga (ítems pendientes / completados). |
| `WorkItemsService`  | `http://localhost:5102`| Gestión de ítems de trabajo: alta, finalización y **algoritmo de distribución**. |

Cada microservicio es un proyecto ASP.NET Core Web API independiente, con
arquitectura simple de **3 capas**, una carpeta por capa:

```
Controllers/  -> capa de presentación: endpoints HTTP + los DTOs que definen
                 el contrato de entrada/salida de esa API (qué recibe y qué
                 devuelve cada endpoint).
Services/     -> capa de negocio: la lógica de la aplicación (incluye el
                 algoritmo de distribución) y las entidades de dominio
                 (User, WorkItem, etc.) sobre las que opera esa lógica.
Data/         -> capa de datos: un almacén en memoria (`UsersDataStore` /
                 `WorkItemsDataStore`), único responsable de guardar y
                 consultar el estado mientras el proceso está corriendo.
```

No hay base de datos real ni se persiste nada a disco: el enunciado no la
exige ("el modelo de datos según su criterio") y, además, los usuarios "ya
existen en otra parte del sistema" — aquí solo necesitamos la referencia de
su `username` para controlar su carga mientras la aplicación está corriendo.
Por eso la capa de datos es simplemente una lista en memoria protegida con un
`lock`, registrada como *singleton* para que los datos no se pierdan entre
requests (si se reinicia el proceso, sí se reinicia el estado — es una
limitación aceptada, no un descuido).

Los DTOs y las entidades de dominio no son capas aparte: son "datos" que
pertenecen a la capa donde se usan (el contrato de la API vive con los
Controllers, las entidades de negocio viven con los Services), por eso no
tienen carpeta propia.

No se comparte código ni base de datos entre ambos microservicios:
`WorkItemsService` solo conoce a `UsersService` a través de su API HTTP
(`Services/UsersApiClient.cs`), igual que lo haría cualquier consumidor externo.

## Por qué dos servicios separados

- **UsersService** asume que los usuarios ya existen en otro sistema (según el
  enunciado), por lo que solo guarda una referencia mínima por `username` más
  los contadores/lista necesarios para la distribución. No maneja autenticación
  ni datos de perfil.
- **WorkItemsService** es dueño del ciclo de vida de los ítems de trabajo
  (creación, estado, finalización) y del algoritmo de distribución. Al decidir
  una asignación, notifica a `UsersService` vía HTTP para que actualice el
  estado del usuario correspondiente.

## Modelo de datos (resumen)

**UsersService** (`Services/User.cs`, `Services/PendingWorkItem.cs`)
- `User`: `Username`, `CompletedCount`, `PendingItems` (lista de `PendingWorkItem`).
- `PendingWorkItem`: copia de control del ítem pendiente (`WorkItemId`, `Title`,
  `DueDate`, `Relevance`, `SortOrder`).

**WorkItemsService** (`Services/WorkItem.cs`)
- `WorkItem`: `Title`, `Description`, `DueDate`, `Relevance` (`Alta`/`Baja`),
  `Status` (`Pendiente`/`Completado`), `AssignedUsername`, `AssignmentReason`
  (motivo de la asignación, para trazabilidad).

## Algoritmo de distribución

Implementado en `WorkItemsService/Services/DistributionService.cs`, se ejecuta
automáticamente cada vez que se crea un ítem de trabajo (`POST /api/workitems`):

1. **Saturación** (siempre aplica primero): un usuario con **más de 3** ítems
   de relevancia **Alta** pendientes queda excluido de la distribución.
   *(Caso límite no cubierto por el enunciado: si TODOS los usuarios quedan
   saturados, se ignora la regla como último recurso para no bloquear la
   asignación; queda registrado en `AssignmentReason`.)*
2. **Vencimiento próximo** (`DueDate` a menos de 3 días desde hoy): se asigna
   al usuario elegible con **menos ítems pendientes**, sin importar la
   relevancia del ítem.
3. **Sin vencimiento próximo**: los ítems de relevancia **Alta** tienen
   prioridad de asignación frente a los de **Baja**, pero el criterio de
   desempate entre usuarios elegibles es el mismo: el que tiene **menor lista
   de pendientes**. A nivel de una asignación individual ambas reglas (2) y (3)
   convergen al mismo criterio de selección una vez excluidos los usuarios
   saturados; el código documenta ambas ramas por separado para reflejar
   fielmente el enunciado y queda expuesto en `AssignmentReason` cuál regla
   disparó la asignación.
4. **Orden de la lista de pendientes**: después de cada asignación o
   finalización, `UsersService` reordena explícitamente la lista de
   pendientes del usuario (`UserService.ResortPendingItems`): primero alta
   relevancia, luego por fecha de entrega más próxima.

Empates de carga se resuelven por orden alfabético de `Username`, para que el
resultado sea determinístico y reproducible en pruebas.

## Cómo correr el proyecto

Requisitos: .NET 8 SDK (o Visual Studio 2022 17.8+).

```bash
# Terminal 1
cd src/UsersService
dotnet run --urls http://localhost:5101

# Terminal 2
cd src/WorkItemsService
dotnet run --urls http://localhost:5102
```

O abriendo `JUAN_RAMIREZ.sln` en Visual Studio 2022 y configurando ambos
proyectos (`UsersService` y `WorkItemsService`) para arrancar juntos
(clic derecho en la solución → *Set Startup Projects* → *Multiple startup
projects*).

Swagger UI disponible en `http://localhost:5101/swagger` y
`http://localhost:5102/swagger`.

`WorkItemsService` necesita la URL base de `UsersService`, configurada en
`WorkItemsService/appsettings.json` → `UsersService:BaseUrl`.

Al iniciar, `UsersService` siembra 3 usuarios de referencia de ejemplo
(`user.a`, `user.b`, `user.c`) para poder probar la distribución de inmediato.

## Endpoints principales

**UsersService**
- `GET /api/users` — lista de usuarios con contadores y pendientes ordenados.
- `GET /api/users/stats` — estadísticas usadas por el algoritmo de distribución.
- `GET /api/users/{username}`
- `POST /api/users` — registra la referencia de un usuario (`{ "username": "..." }`).

**WorkItemsService**
- `GET /api/workitems`
- `GET /api/workitems/{id}`
- `GET /api/workitems/by-user/{username}`
- `POST /api/workitems` — crea un ítem y dispara la distribución automática.
  ```json
  { "title": "Revisión de contrato", "description": "opcional", "dueDate": "2026-07-28", "relevance": "Alta" }
  ```
- `POST /api/workitems/{id}/complete` — marca el ítem como completado y
  notifica a `UsersService`.

## Ejemplo verificado (recomendaciones del enunciado)

Usuario A con 3 ítems (2 alta relevancia, 1 no relevante) y usuario B con 1
ítem no relevante. Al crear un nuevo ítem de alta relevancia con vencimiento en
2 días, el sistema lo asigna a **B**, por tener menos ítems pendientes
(la regla de vencimiento próximo prevalece sobre relevancia). Este y otros
escenarios (saturación, reordenamiento, finalización) fueron probados
manualmente contra ambos servicios corriendo en paralelo.
