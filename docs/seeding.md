### Database Seeding

`AetherDataSeeder` is responsible for adding initial data to the database and making sure every realm has a default `Member` role.

The seeder creates a private demonstration realm with a sample owner account, membership, role, category, text channel, voice channel, channel permission override and message. All records are connected through the same relationships used by the rest of the application.

The sample owner uses the username `aether-demo-owner` and the email `aether-demo-owner@seed.invalid`. The account has no password and its email is unconfirmed, so it cannot be used to sign in. The realm is private and belongs to this account.

The realm contains a `Getting Started` category with a `general` text channel and a `Hangout` voice channel. It also has a `Member` role with the `ViewChannel`, `SendMessages` and `Connect` permissions. This role is assigned to the sample owner's membership. An explicit `ViewChannel` allow is also configured for the `general` channel. A sample message is added to demonstrate the relationship between messages, channels and their authors.

The demonstration realm uses a fixed invitation code: `aether-demo-evaluator-2026`. This allows evaluators to register their own accounts and join the realm through the dashboard without needing access to the sample owner's account.

Besides creating the demonstration realm, the seeder also checks existing realms and their active memberships. If a realm doesn't have a `Member` role, one is created. If an active member doesn't have that role assigned, it is added to their membership. This also takes care of memberships created before the default role was introduced.

The default role's name, description, color and permissions are defined in `RealmRoleDefaults` so they can be reused by the seeder and other services instead of being defined separately in multiple places.

Fixed identifiers are used for the demonstration records so the seeder can recognize them when it runs again. Before creating the realm, it checks whether it already exists. If it does, the realm isn't created again and its invitation code is updated. The role assignment checks also prevent duplicate roles and assignments.

Seeding is configured through EF Core's `UseSeeding` and `UseAsyncSeeding` methods in `DatabaseExtensions`. Both methods perform the same operations, using synchronous and asynchronous database access respectively.

To initialize the database, run:

```powershell
dotnet ef database update --project Aether.Data --startup-project Aether.Web
```

The connection string is configured through User Secrets and is, of coarse, not included in the repository.
