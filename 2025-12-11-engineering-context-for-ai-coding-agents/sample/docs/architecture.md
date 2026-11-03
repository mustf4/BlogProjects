# Architecture

Contoso Inventory is layered. Dependencies point inward, and ArchitectureTests enforces the rules below on every build.

| Project | May depend on | Must not depend on |
|---|---|---|
| Contoso.Inventory.Domain | nothing | any other project, any package |
| Contoso.Inventory.Application | Domain | Infrastructure, Entity Framework Core |
| Contoso.Inventory.Infrastructure | Application, Domain, Entity Framework Core | Api, Worker |
| Contoso.Inventory.Api, Contoso.Inventory.Worker | Infrastructure, Application, Domain | each other |

Application declares the interfaces it needs, such as `IOrderRepository`, and Infrastructure implements them.
