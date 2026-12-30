---
name: dotnet-clean-api
description: Scaffold endpoints, CQRS handlers, FluentValidation validators, manual DTO mappers, and EF Core configurations following Clean Architecture in .NET 10.
---

# .NET 10 Clean Architecture Skill

## Rules
- One feature = one folder under `Application/Features/<Feature>/` containing `Command/Query`, `Handler`, `Validator`, and `Response DTO`.
- Use manual extension methods for entity-to-DTO mapping (`ToDto()`).
- Return RFC 7807 `ProblemDetails` for validation and domain errors (400/404/409 Conflict for taken slot).
- Never leak domain entities or `CancellationTokenHash` in API responses.
- Protect all `/api/admin/*` endpoints with JWT stored in an `HttpOnly`, `Secure`, `SameSite=Lax` cookie.