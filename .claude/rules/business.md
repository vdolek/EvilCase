---
paths:
  - "src/Api/**"
  - "src/Business/**"
  - "src/Data/**"
---

# Layers

```
App → Api.Client → (HTTP) → Api → Business → Data
                             ↓        ↓        ↓
                       Api.Contract → Domain ←─┘
```

`Tests/EvilCase.Tests/Architecture/LayerTests` pins every arrow and says what each one is for.
What it cannot see:

- There is no second model set.
- `EvilCase.Auth` is a closed module behind `IAuthService`, exempt from the layering.
- The outcome of a business write is its own enum or the shared `DeleteOutcome`.

## Queries

- One `IQueryable` extension step per rule, composed by a reader; a step returns `IQueryable`,
  and the last one projects into the contract DTO.
- A read that yields one row is one step that returns the row, not an `IQueryable`.

## Tenancy

`IUserContext` is the only place tenant and user resolve; a query takes it, never a `tenantId`
parameter or `HttpContext`. Every tenant entity implements `ITenantEntity`, carries a query filter
on `TenantId` and leads its unique indexes with it. The user carries the filter, not the index: its
e-mail is unique deployment-wide, and a lookup before a tenant is known ignores the filter.
`SaveChanges` refuses another tenant's row, fills a user-owned row's `UserId` from it and refuses
another user's row. Work outside a request enters both ids at once.

## Secrets

The exception from `server.md`: a secret the user enters for the application's own use, such as the
API key of the AI provider, stands in the database (EC-0044). It is encrypted through
`ISecretCipher`, sits in a table without history and never leaves in a response, an export or a log.
