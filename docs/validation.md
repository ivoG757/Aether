# Validation

Shared validation constraints are stored in `Aether.GCommon` so they can be reused throughout the project.

Validation is applied at multiple levels:

- Web view models use DataAnnotations for MVC model validation and client-side feedback.
- Service request DTOs use DataAnnotations where appropriate. Service methods enforce request constraints through `AttributeValidator` or explicit checks, so they remain protected when called outside an MVC controller.
- Domain models use attributes, while EF Core configuration defines database column constraints.
- Business rules that depend on application state are enforced in the service layer.

Database foreign keys, unique indexes, and length constraints provide the final layer of data integrity.
