# GitHub Actions CI/CD con .NET 10 — Guida Completa

> **Repo companion** dell'articolo: *"Da zero alla pipeline professionale: GitHub Actions + CI/CD con ASP.NET Core"*

[![CI](https://github.com/YOUR_USERNAME/dotnet-cicd-demo/actions/workflows/ci.yml/badge.svg)](https://github.com/YOUR_USERNAME/dotnet-cicd-demo/actions/workflows/ci.yml)
[![CD](https://github.com/YOUR_USERNAME/dotnet-cicd-demo/actions/workflows/cd.yml/badge.svg)](https://github.com/YOUR_USERNAME/dotnet-cicd-demo/actions/workflows/cd.yml)

> **Stack:** .NET 10 LTS · ASP.NET Core Minimal APIs · EF Core 10 · xUnit 2.9 · FluentAssertions 7

---

## 🗂️ Struttura del progetto

```
dotnet-cicd-demo/
├── .github/
│   └── workflows/
│       ├── ci.yml                  # Build + Test + Coverage su ogni push/PR
│       ├── cd.yml                  # Deploy su Azure (Staging → Approval → Prod)
│       ├── pr-check.yml            # Feedback rapido sulle Pull Request
│       └── dotnet-build-test.yml   # Reusable workflow (DRY)
├── src/
│   └── TodoApi/                    # ASP.NET Core Minimal API
│       ├── Data/                   # EF Core DbContext + Repository
│       ├── DTOs/                   # Record types in/out
│       ├── Endpoints/              # Minimal API handlers
│       └── Models/                 # Domain entities
├── tests/
│   └── TodoApi.Tests/              # Unit + Integration tests (xUnit)
└── TodoApi.sln
```

---

## ⚡ Avvio rapido in locale

```bash
git clone https://github.com/YOUR_USERNAME/dotnet-cicd-demo.git
cd dotnet-cicd-demo

# Build
dotnet build

# Test
dotnet test

# Run
dotnet run --project src/TodoApi
```

API disponibile su `http://localhost:5000`.
UI interattiva (Scalar) su `http://localhost:5000/scalar/v1` — solo in Development.

---

## 🔄 Workflow GitHub Actions — Overview

### `ci.yml` — Continuous Integration

Si attiva su ogni **push** su `main`/`develop` e su ogni **Pull Request**.

| Job | Descrizione |
|---|---|
| `build` | Restore NuGet + Build Release |
| `test` | Esegue tutti i test + raccoglie coverage (Cobertura) |
| `matrix-build` | Testa su .NET 8 e 10 in parallelo |

**Features chiave:**
- ✅ Cache NuGet (risparmia ~60% del tempo di restore)
- ✅ Report dei test come GitHub Check
- ✅ Coverage commentato automaticamente sulla PR
- ✅ Matrix build per compatibilità multi-versione

### `cd.yml` — Continuous Deployment

Si attiva al **merge su `main`**.

```
Build & Publish
      ↓
Deploy → Staging
      ↓
Smoke Test (health check)
      ↓
[Approval manuale] ← configurabile in Settings > Environments
      ↓
Deploy → Production
      ↓
Health Check + Summary
```

**Features chiave:**
- ✅ Gate pre-deploy: i test devono passare prima del deploy
- ✅ Artifact riutilizzato tra staging e prod (stesso binario)
- ✅ Versioning automatico: `{date}-{sha7}`
- ✅ Smoke test con retry automatico (gestisce il cold start)
- ✅ Approval gate manuale prima della production
- ✅ Deploy summary in GitHub Actions UI

### `pr-check.yml` — PR Feedback

Feedback veloce (<2 min) su ogni PR. Ideale come **required status check**.

**Features chiave:**
- ✅ `concurrency` group: cancella run precedenti della stessa PR
- ✅ Path filtering: non parte se cambiano solo la doc
- ✅ `TreatWarningsAsErrors`: nessun warning sfugge in PR

### `dotnet-build-test.yml` — Reusable Workflow

Workflow riutilizzabile. Evita copy-paste tra pipeline diverse.

```yaml
# Utilizzo da un altro workflow:
jobs:
  build:
    uses: ./.github/workflows/dotnet-build-test.yml
    with:
      dotnet-version: '10.x'
      run-coverage: true
```

---

## 🔐 Configurazione Secrets & Variables

### Per il CD su Azure, configura in Settings > Secrets:

| Secret | Descrizione |
|---|---|
| `AZURE_WEBAPP_PUBLISH_PROFILE_STAGING` | Scaricabile dal portale Azure → App Service → Get publish profile |
| `AZURE_WEBAPP_PUBLISH_PROFILE_PROD` | Stesso, per la web app di produzione |

### Variables (Settings > Variables > Actions):

| Variable | Esempio |
|---|---|
| `AZURE_WEBAPP_NAME_STAGING` | `todo-api-staging` |
| `AZURE_WEBAPP_NAME_PROD` | `todo-api-prod` |

---

## 🛡️ Branch Protection (Best Practice)

Configura in **Settings > Branches > Branch protection rules** per `main`:

- [x] Require status checks to pass before merging
  - `PR Validation` (da `pr-check.yml`)
  - `Build` e `Test & Coverage` (da `ci.yml`)
- [x] Require branches to be up to date before merging
- [x] Require pull request before merging

---

## 🧪 Il progetto demo: Todo API

Una Web API ASP.NET Core 10 con:
- **Minimal APIs** per gli endpoint REST
- **OpenAPI nativo** (Microsoft.AspNetCore.OpenApi) + **Scalar** come UI — niente più Swashbuckle
- **Entity Framework Core 10** con InMemory (dev) / SQL Server (prod)
- **Repository pattern** con interfaccia mockabile nei test
- **xUnit 2.9 + FluentAssertions 7** per unit e integration test
- **WebApplicationFactory** per i test di integrazione in-process

### Endpoint disponibili

```
GET    /api/todos         → Lista tutti i todo
GET    /api/todos/{id}    → Singolo todo
POST   /api/todos         → Crea un todo
PUT    /api/todos/{id}    → Aggiorna un todo
DELETE /api/todos/{id}    → Elimina un todo
GET    /health            → Health check (usato dal CD)
GET    /openapi/v1.json   → Schema OpenAPI (solo Development)
GET    /scalar/v1         → UI interattiva Scalar (solo Development)
```

---

## 📦 Pacchetti principali

| Pacchetto | Versione | Scopo |
|---|---|---|
| `Microsoft.AspNetCore.OpenApi` | 10.0.0 | OpenAPI nativo (sostituisce Swashbuckle) |
| `Scalar.AspNetCore` | 2.* | UI interattiva per le API |
| `Microsoft.EntityFrameworkCore.SqlServer` | 10.0.0 | ORM produzione |
| `Microsoft.EntityFrameworkCore.InMemory` | 10.0.0 | DB in-memory per i test |
| `xunit` | 2.9.3 | Framework di test |
| `FluentAssertions` | 7.0.0 | Assertion leggibili |
| `coverlet.collector` | 6.0.4 | Code coverage (formato Cobertura) |

---

## 🔧 Troubleshooting comune

### Il workflow non parte
→ Controlla la sintassi YAML su [yaml-validator](https://www.yamllint.com/). YAML è **indentation-sensitive**.

### Cache NuGet non funziona
→ Verifica che il `key` includa `hashFiles('**/*.csproj')`. Se aggiungi un pacchetto, la cache si invalida automaticamente.

### Il deploy fallisce con 403
→ Verifica che il publish profile nel secret sia aggiornato. Rigeneralo dal portale Azure.

### I test falliscono solo in CI
→ Controlla i timezone (`DateTime.UtcNow` invece di `DateTime.Now`) e le culture di sistema. Verifica che il `.csproj` abbia `<InvariantGlobalization>true</InvariantGlobalization>`.

### `WebApplicationFactory` non trova il `Program`
→ Assicurati di avere `public partial class Program { }` in fondo a `Program.cs`.

### Errori CS0246 su `[Fact]` o `IClassFixture`
→ Aggiungi `using Xunit;` esplicitamente nei file di test. Con `ImplicitUsings` abilitato, i namespace xUnit non vengono inclusi automaticamente.

### `WithOpenApi()` segnato come obsoleto
→ In .NET 10 è deprecato. Rimuovilo da `MapGroup()` e dagli endpoint: il metadata OpenAPI viene generato automaticamente da `Microsoft.AspNetCore.OpenApi`.

---

## 📖 Risorse collegate

- [GitHub Actions documentation](https://docs.github.com/en/actions)
- [dotnet CLI reference](https://learn.microsoft.com/en-us/dotnet/core/tools/)
- [OpenAPI in ASP.NET Core (.NET 10)](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/openapi/overview)
- [Scalar per ASP.NET Core](https://scalar.com/blog/scalar-dotnet)
- [Azure App Service deploy action](https://github.com/Azure/webapps-deploy)
- [Coverlet — code coverage](https://github.com/coverlet-coverage/coverlet)

---

*Articolo completo → [link articolo]*
