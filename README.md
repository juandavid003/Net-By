# Gestión y Distribución de Ítems de Trabajo

Prueba práctica — Juan Ramírez. Backend en **C# / .NET 8** (compatible con Visual
Studio 2022), compuesto por **dos microservicios independientes**:

| Microservicio      | Puerto (perfil `http`) | Responsabilidad                                                            |
|---------------------|------------------------|-----------------------------------------------------------------------------|
| `UsersService`      | `http://localhost:5101`| Gestión de usuarios: registro de referencia y seguimiento de su carga (ítems pendientes / completados). |
| `WorkItemsService`  | `http://localhost:5102`| Gestión de ítems de trabajo: alta, finalización y **algoritmo de distribución**. |

Cada microservicio es un proyecto ASP.NET Core Web API independiente, con
arquitectura MVC simple (sin interfaces ni DTOs de por medio, los Controllers
reciben y devuelven directamente las entidades de `Models`):

```
Controllers/  -> capa de presentación: endpoints HTTP (los "C" de MVC).
Services/     -> capa de negocio: la lógica de la aplicación, incluido el
                 algoritmo de distribución.
Models/       -> entidades de dominio (User, WorkItem, etc.) — los mismos
                 objetos que reciben y devuelven los Controllers (los "M").
Data/         -> capa de datos: un almacén en memoria (`UsersDataStore` /
                 `WorkItemsDataStore`), único responsable de guardar y
                 consultar el estado mientras el proceso está corriendo.
```

No hay `Views` porque son APIs puras (devuelven JSON, no HTML). Tampoco hay
interfaces (`IUserService`, etc.) ni clases DTO separadas: cada `Service` es
una clase concreta inyectada directamente, y los endpoints trabajan sobre los
mismos `Models` que persiste la capa de datos. Es la variante más simple que
sigue cumpliendo "3 capas o N capas" sin añadir indirección que no aporta
valor en un proyecto de este tamaño.

No hay base de datos real ni se persiste nada a disco: el enunciado no la
exige ("el modelo de datos según su criterio") y, además, los usuarios "ya
existen en otra parte del sistema" — aquí solo necesitamos la referencia de
su `username` para controlar su carga mientras la aplicación está corriendo.
Por eso la capa de datos es simplemente una lista en memoria protegida con un
`lock`, registrada como *singleton* para que los datos no se pierdan entre
requests (si se reinicia el proceso, sí se reinicia el estado — es una
limitación aceptada, no un descuido).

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

**UsersService** (`Models/User.cs`, `Models/PendingWorkItem.cs`)
- `User`: `Username`, `CompletedCount`, `PendingItems` (lista de `PendingWorkItem`),
  más `PendingCount`, `HighRelevancePendingCount` e `IsSaturated` calculados a
  partir de `PendingItems` (propiedades de solo lectura, no se guardan aparte).
- `PendingWorkItem`: copia de control del ítem pendiente (`WorkItemId`, `Title`,
  `DueDate`, `Relevance`, `SortOrder`).

**WorkItemsService** (`Models/WorkItem.cs`)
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
- `GET /api/users` — lista de usuarios (incluye `PendingCount`, `HighRelevancePendingCount` e `IsSaturated`, calculados directamente en el modelo `User`; esta es la misma lista que consume el algoritmo de distribución de `WorkItemsService`).
- `GET /api/users/{username}`
- `POST /api/users` — registra la referencia de un usuario (`{ "username": "..." }`).
- `POST /api/users/{username}/assign` y `POST /api/users/{username}/complete/{workItemId}` — usados internamente por `WorkItemsService` para notificar asignaciones y finalizaciones; no se llaman a mano.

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

## Probar las rutas con Postman

No hay una colección exportada; los ejemplos abajo alcanzan para armar las
requests a mano en Postman (`New` → `HTTP Request`) o importarlas como `curl`
con *Import → Raw text*. Con ambos servicios corriendo (ver arriba), estos son
todos los endpoints disponibles:

### UsersService (`http://localhost:5101`)

**1. Listar usuarios**
```
GET http://localhost:5101/api/users
```

**2. Obtener un usuario por username**
```
GET http://localhost:5101/api/users/user.a
```

**3. Registrar un usuario**
```
POST http://localhost:5101/api/users
Content-Type: application/json

{ "username": "user.d" }
```

**4. Asignar un ítem pendiente a un usuario** (uso interno de `WorkItemsService`;
se puede probar suelto para inspeccionar el efecto sobre `PendingItems`)
```
POST http://localhost:5101/api/users/user.a/assign
Content-Type: application/json

{
  "workItemId": 999,
  "title": "Ítem de prueba",
  "dueDate": "2026-08-01",
  "relevance": "Alta",
  "sortOrder": 0
}
```

**5. Completar un ítem de un usuario** (también de uso interno)
```
POST http://localhost:5101/api/users/user.a/complete/999
```

### WorkItemsService (`http://localhost:5102`)

**6. Listar ítems de trabajo**
```
GET http://localhost:5102/api/workitems
```

**7. Obtener un ítem por id**
```
GET http://localhost:5102/api/workitems/1
```

**8. Listar ítems por usuario asignado**
```
GET http://localhost:5102/api/workitems/by-user/user.a
```

**9. Crear un ítem de trabajo** (dispara la distribución automática; requiere
que `UsersService` esté corriendo, porque `WorkItemsService` lo llama vía HTTP)
```
POST http://localhost:5102/api/workitems
Content-Type: application/json

{
  "title": "Revisión de contrato",
  "description": "opcional",
  "dueDate": "2026-07-28",
  "relevance": "Alta"
}
```

**10. Completar un ítem de trabajo**
```
POST http://localhost:5102/api/workitems/1/complete
```

### Flujo sugerido para probar la distribución de punta a punta

1. `GET /api/users` en `5101` para ver los 3 usuarios sembrados (`user.a`,
   `user.b`, `user.c`), todos sin ítems pendientes.
2. `POST /api/workitems` en `5102` un par de veces con distinta `relevance` y
   `dueDate` para ver cómo cambia la asignación (revisar el campo
   `assignedUsername` y `assignmentReason` de la respuesta).
3. `GET /api/users` de nuevo en `5101` para confirmar que `pendingItems`,
   `pendingCount` e `isSaturated` del usuario asignado se actualizaron.
4. `POST /api/workitems/{id}/complete` en `5102` con el id devuelto en el
   paso 2, y repetir el `GET /api/users` para ver el `completedCount`
   incrementado y el ítem removido de `pendingItems`.

Alternativa sin armar las requests a mano: importar en Postman la spec
OpenAPI de cada servicio (`Import → Link`) apuntando a
`http://localhost:5101/swagger/v1/swagger.json` y
`http://localhost:5102/swagger/v1/swagger.json` — Postman genera la colección
completa automáticamente.

## Ejemplo verificado (recomendaciones del enunciado)

Usuario A con 3 ítems (2 alta relevancia, 1 no relevante) y usuario B con 1
ítem no relevante. Al crear un nuevo ítem de alta relevancia con vencimiento en
2 días, el sistema lo asigna a **B**, por tener menos ítems pendientes
(la regla de vencimiento próximo prevalece sobre relevancia). Este y otros
escenarios (saturación, reordenamiento, finalización) fueron probados
manualmente contra ambos servicios corriendo en paralelo.
