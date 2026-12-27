---
paths:
  - "src/Data/**"
---

# Data

`EvilCase.Data` holds the schema and the way to reach the database (SDD-018). Read the model
SDDs under `docs/sdd/` and the fixtures under `Tests/EvilCase.Tests/Data/Model/` before changing
an entity; below is what neither says.

- The domain's word wins over a language keyword: the type is `Case`, with `@case` where it
  collides.
- A test reads check constraints from `IDesignTimeModel`; `context.Model` has dropped them.
- The application reads and writes through `IDbSession.Current`.
- A change to an entity changes the sample-data seeder in the same commit.

## Migrations

- Run `dotnet build --no-incremental` once after adding a migration.
- A column added to a historized table is added to its mirror too, always nullable; a dropped
  column stays in the mirror and the record function goes to a named column list.
