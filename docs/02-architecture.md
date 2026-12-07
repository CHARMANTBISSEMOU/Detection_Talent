# Phase 2 — Architecture technique

Clean Architecture, .NET 8 LTS.

```
Desktop (Avalonia, MVVM) ──HTTP──► Api (ASP.NET Core)
                                     │
                         Application (cas d'usage, interfaces)
                                     │
        Infrastructure (EF Core/Npgsql, JWT, e-mail, stockage) ──► PostgreSQL
                                     │
                              Domain (entités, règles)
Shared : contrats partagés Api ↔ Desktop
```

Règles de dépendance : `Domain` ne dépend de rien ; `Application` dépend de `Domain` ;
`Infrastructure` dépend de `Application` + `Domain` ; `Api` dépend d'`Application`, `Infrastructure`, `Shared` ;
`Desktop` ne dépend que de `Shared` (il parle à l'API en HTTP, jamais directement à la base).

Secrets : User Secrets (dev), variables d'environnement (prod). Aucun mot de passe dans le dépôt.
