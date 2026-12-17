# Validation

## Entity validation

Shared validation constraints are stored in `Aether.GCommon` so they can be reused throughout the project.

Validation is applied at multiple levels:

- Web view models use DataAnnotations for MVC model validation and client-side feedback.
- Service request DTOs use DataAnnotations where appropriate. Service methods enforce request constraints through `AttributeValidator` or explicit checks, so they remain protected when called outside an MVC controller.
- Domain models use attributes, while EF Core configuration defines database column constraints.
- Business rules that depend on application state are enforced in the service layer.

Database foreign keys, unique indexes, and length constraints provide the final layer of data integrity.

## Permissions

`PermissionService` handles Aether's authorization logic, determining whether users are allowed to perform operations within realms and their channels.

### Realm-level permissions

`CheckRealmPermissionAsync` evaluates whether an active realm member has the required realm-level permission.

The check considers the following:

- **Realm Owner:** The realm owner bypasses the individual permission requirement.
- **Administrator:** Members with the `Administrator` permission are granted access to realm-level operations.
- **Assigned Roles:** Other members must have an assigned role containing the required permission.

### Channel-level permissions

Channel-level authorization is handled by `PermissionService`. Both `CheckChannelPermissionAsync` and `GetPermittedChannelIdsAsync` use the shared `BuildChannelAccessQuery` method to evaluate channel permissions consistently.

The evaluation considers three factors:

- **Explicit Channel Allow:** If any assigned role explicitly allows the requested permission in a channel, access is granted. Explicit allows take precedence over explicit denials across the user's assigned roles.

- **Realm-level Permission Inheritance:** If no explicit channel allow exists, the user can inherit the requested permission from any assigned role that grants it at realm level, provided that no assigned role explicitly denies that permission in the channel.

- **Privileged Access:** The realm owner and members with the `Administrator` permission bypass channel-level permission evaluation.

The effective permission is determined by the following logic:

`IsOwner || IsAdministrator || ExplicitChannelAllow || (RealmPermission && !ExplicitChannelDeny)`

All channel authorization checks require active realm membership. Deleted memberships and deleted user accounts are excluded from the authorization.

#### Permission checking

`CheckChannelPermissionAsync` evaluates whether a user has the specified permission within a particular channel and returns a `ResponseStatus` indicating the outcome.

#### Permitted channel retrieval

`GetPermittedChannelIdsAsync` retrieves the identifiers of all channels within a realm that the user is permitted to access with the specified permission.

It uses the same authorization rules as `CheckChannelPermissionAsync`, ensuring consistent permission enforcement when retrieving channel resources.
Invalid arguments, inactive memberships, or the absence of accessible channels result in an empty collection.

### Response statuses

The permission-checking methods return a `ResponseStatus` indicating the outcome:

- `Success`: The user is authorized to perform the requested operation.
- `Forbidden`: The user is an active member but lacks the required permission.
- `NotFound`: The requested realm or channel, or the user's active membership, could not be found.
- `InvalidRequest`: One or more arguments are invalid.

`GetPermittedChannelIdsAsync` returns an empty collection instead of a `ResponseStatus` when its arguments are invalid or no accessible channels are found.

### Response statuses

The service returns a `ResponseStatus` indicating the outcome:

- `Success`: The user is authorized to perform the requested operation.
- `Forbidden`: The user is an active member but lacks the required permission.
- `NotFound`: The requested realm or channel, or the user's active membership, could not be found.
- `InvalidRequest`: One or more arguments are invalid.
