# Database Design

### Realm

A `Realm` represents a community within Aether. Users and realms have a many-to-many relationship: a user can belong to many realms, and a realm can contain many users. `RealmUser` represents each membership. Every realm has exactly one owner, referenced by the required `OwnerId` foreign key. The owner relationship restricts physical deletion, preventing an owner account from being removed while a realm still references it. The account-deletion workflow must transfer ownership first.

### ApplicationUser

`ApplicationUser` represents a user's account in Aether. A user can belong to many realms through `RealmUser`. The account supports soft deletion so historical records can retain their references to it. There is no global query filter, because some operations need to retrieve soft-deleted users when displaying historical data. The intended display for a deleted message author is “Deleted User”; that display behavior still needs to be implemented.

### RealmUser

`RealmUser` represents a user's membership in a realm and serves as the linking entity for the many-to-many relationship between `ApplicationUser` and `Realm`. It stores information associated with the membership. It supports soft deletion so the membership record and historical references can be retained when a user leaves a realm.

### Role

A `Role` belongs to exactly one realm, and a realm can contain many roles. Roles group permissions and can be assigned to members through their memberships. Each role has a `Permissions` property represented by the `RealmPermission` flags enumeration, allowing one role to contain multiple permission flags. These permissions determine which realm-level operations a user can perform.

### RealmUserRole

`RealmUserRole` represents the many-to-many relationship between `RealmUser` and `Role`. It allows a membership to hold many roles, while a role can be assigned to many memberships. The entity uses a composite primary key consisting of `RealmId`, `UserId`, and `RoleId`, preventing the same role from being assigned to the same membership more than once. A composite foreign key consisting of `RealmId` and `RoleId` references the corresponding role, ensuring that a membership cannot be assigned a role from another realm.

### ChannelPermission

`ChannelPermission` links a channel to a role and stores channel-specific allow and deny permission masks. A channel can have overrides for multiple roles, and a role can have overrides in multiple channels. The intended behavior is for permission flags that are not explicitly allowed or denied to inherit their values from the role's realm-wide permissions. **Channel-override evaluation is not implemented yet, and the conflict rule for overrides from different roles still needs to be defined**.

### Category

A `Category` belongs to exactly one realm, and a realm can contain many categories. Categories organize channels within a realm. Each category has a `Position` property that determines its order within the realm. A category can contain multiple channels, and each channel belongs to one category.

### BaseChannel

`BaseChannel` is the abstract base entity for the channel types supported by Aether. `TextChannel` and `VoiceChannel` inherit from it, sharing common properties and relationships. EF Core uses Table-per-Hierarchy (TPH) inheritance mapping to store both channel types in one database table. A discriminator column identifies each concrete channel type. Each channel also has a `Position` property that determines its order within its category.

### TextChannel

`TextChannel` represents a text-based communication channel. It inherits common properties and relationships from `BaseChannel` and adds text-specific data, including its messages. **Message operations currently check realm membership, but role-based channel permissions are yet to be enforced**

### VoiceChannel

`VoiceChannel` represents a voice-based communication channel. It inherits common properties and relationships from `BaseChannel`. Voice-specific session state, such as which users are currently connected, is not introduced in this entity yet.

### Message

A `Message` represents a message sent in a text channel. Each message belongs to a `TextChannel` and references the `ApplicationUser` who authored it. Messages retain their relationship with the original author when the account is soft-deleted, preserving historical records. The message query currently returns the stored username and profile picture; it still needs to display "Deleted User" for soft-deleted authors.

### Deletion

Deleting a `Category` cascades to delete its associated `Channels`, which then cascades to delete their associated `Messages`. This is the current design choice, as channels cannot **_yet_** exist independently of their categories.

Deleting a `Realm` also cascades to its dependent entities, including categories, channels, messages, roles and their associated relationship records. This ensures that realm-owned data is removed when the realm is deleted.
`ApplicationUser` and `RealmUser` support soft deletion to preserve historical records and their relationships, preventing inconsistencies caused by physically removing records that are still referenced by other entities.
All other dependent entities are physically deleted through the configured cascade deletion behavior.
