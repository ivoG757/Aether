# Database Design

### Realm

A `Realm` represents a community within Aether. Users and realms have a many-to-many relationship: a user can belong to many realms, and a realm can contain many users. `RealmUser` represents each membership. Every realm has exactly one owner, referenced by the required `OwnerId` foreign key. The owner foreign key uses Restrict, so the database blocks physical deletion while a realm still points to that account. Account deletion currently soft-deletes users. Aether does not have an ownership-transfer flow yet, so one will be needed before physical deletion is added.

### ApplicationUser

`ApplicationUser` represents a user's account in Aether. A user can belong to many realms through `RealmUser`. The account supports soft deletion so historical records can retain their references to it. There is no global query filter because message history still needs to read soft-deleted users.

### RealmUser

`RealmUser` represents a user's membership in a realm and serves as the linking entity for the many-to-many relationship between `ApplicationUser` and `Realm`. It stores information associated with the membership. It supports soft deletion so the membership record and historical references can be retained when a user leaves a realm.

### Role

A `Role` belongs to exactly one realm, and a realm can contain many roles. Roles group permissions and can be assigned to members through their memberships. Each role has a `Permissions` property represented by the `RealmPermission` flags enumeration, allowing one role to contain multiple permission flags. These permissions determine which realm-level operations a user can perform.

### RealmUserRole

`RealmUserRole` represents the many-to-many relationship between `RealmUser` and `Role`. It allows a membership to hold many roles, while a role can be assigned to many memberships. The entity uses a composite primary key consisting of `RealmId`, `UserId`, and `RoleId`, preventing the same role from being assigned to the same membership more than once. A composite foreign key consisting of `RealmId` and `RoleId` references the corresponding role, ensuring that a membership cannot be assigned a role from another realm.

### ChannelPermission

`ChannelPermission` links a channel to a role and stores channel-specific allow and deny permission masks. A channel can have overrides for multiple roles, and a role can have overrides in multiple channels. Permission flags that are not explicitly allowed or denied to inherit their values from the role's realm-wide permissions.

### Category

A `Category` belongs to exactly one realm, and a realm can contain many categories. Categories organize channels within a realm. Each category has a `Position` property that determines its order within the realm. A category can contain multiple channels, and each channel belongs to one category.

### BaseChannel

`BaseChannel` is the abstract base entity for the channel types supported by Aether. `TextChannel` and `VoiceChannel` inherit from it, sharing common properties and relationships. EF Core uses Table-per-Hierarchy (TPH) inheritance mapping to store both channel types in one database table. A discriminator column identifies each concrete channel type. Each channel also has a `Position` property that determines its order within its category.

### TextChannel

`TextChannel` represents a text-based communication channel. It inherits common properties and relationships from `BaseChannel` and adds text-specific data, including its messages. MessageService checks ViewChannel before returning messages and SendMessages before creating one. PermissionService applies realm roles and channel overrides for both checks.

### VoiceChannel

`VoiceChannel` represents a voice-based communication channel. It inherits common properties and relationships from `BaseChannel`. Voice-specific session state, such as which users are currently connected, is not introduced in this entity yet.

### Message

A `Message` represents a message sent in a text channel. Each message belongs to a `TextChannel` and references the `ApplicationUser` who authored it. Messages retain their relationship with the original author when the account is soft-deleted, preserving historical records. MessageService displays a deleted author as “Deleted User” and returns no profile picture.

### Deletion

Deleting a `Category` cascades to its channels. Deleting a text channel also deletes its messages. Channels currently must belong to a category.

At the database level, deleting a Realm is configured to cascade to its categories, channels, messages, roles and relationship records. The app does not currently have a realm-deletion feature.
`ApplicationUser` and `RealmUser` support soft deletion to preserve historical records and their relationships, preventing inconsistencies caused by physically removing records that are still referenced by other entities.
All other dependent entities are physically deleted through the configured cascade deletion behavior.
