# Codebase Contracts

Pairs (or chains) of files that **must agree** with each other. When one side changes, the other must change too, or something breaks.

> **Reminder:** at the end of every walkthrough session, ask Claude: *"Update CODEBASE_CONTRACTS.md with any new contracts from today."*

**How to use this file**
- For each contract, be able to answer: *what* must match, and *what breaks* if it doesn't.
- Drill: cover the "If they don't" column and answer from memory, then check with Shift+F12 / Find All References.
- Status: ✅ = seen in the walkthrough · 🔜 = coming up, verify when we get there

---

## Backend: classification pipeline

| # | These must agree… | …on | If they don't | Guarded by | Status |
|---|---|---|---|---|---|
| 1 | `ClassificationSchemaBuilder` ↔ `ModelResponseDto` | JSON field names: `line_id`, `reasoning`, `rule_ids`, `confidence`, `label` | Parsing doesn't fail: the mismatched field just comes back `null` (.NET 8 default). E.g. `rule_ids` → `RuleIds` is null → `CitationResolver` crashes looping over it → uncaught → **500**, not a clean 502 | `ClassificationSchemaBuilderTests` hard-codes the schema names, so renaming on the **schema** side fails a test. Renaming on the **DTO** side only is not caught | ✅ |
| 2 | Schema `enum` values ↔ `ParseLabel` / `ParseConfidence` (in `ClassificationService`) ↔ `ClassificationLabel` / `ConfidenceLevel` enums | Allowed values: `Construction`/`Services`, `high`/`low` | AI's answer is rejected with `ClassificationModelException`, so the caller gets a 502 | `ClassificationServiceTests` (partly) | ✅ |
| 3 | `cis_rules_index.json` → `RulesData.RuleIds` → schema `rule_ids` enum → `RulesData.RulesById` → `CitationResolver` | The set of valid rule IDs | AI can't cite a real rule, or cites one that won't resolve (`Resolved=false`) | `CitationResolverTests` | ✅ |
| 4 | `cis_rules.md` → `RulesData.RulesText` → `{rules_text}` in `ClassificationPrompt` | The rules the AI actually reads | AI classifies without (or with outdated) rules | Nothing automatic | ✅ |
| 5 | Schema field **order** ↔ `ClassificationSchemaBuilderTests` | `reasoning` comes **before** `label` | Label is committed before any reasoning, so the reasoning becomes decorative | `ClassificationSchemaBuilderTests` | ✅ |
| 6 | `ClassificationPrompt` wording ↔ POC validated test set | Exact prompt text (validated at 95.7%) | Behaviour silently changes; accuracy unknown until re-tested | Only re-running the POC | ✅ |

## Backend: extraction pipeline (reading an uploaded invoice)

| # | These must agree… | …on | If they don't | Guarded by | Status |
|---|---|---|---|---|---|
| 18 | `InvoiceExtractionSchemaBuilder` ↔ `ExtractionResponseDto` | JSON field names: `invoice_number`, `supplier`, `customer`, `date`, `line_items` → `description`, `amount_gbp` | Same as #1: the mismatched field comes back `null` instead of an error | Nothing automatic (no schema test for extraction) | ✅ |
| 19 | Schema `["string","null"]` ↔ DTO `string?` ↔ `InvoiceExtractionPrompt` ("return null rather than guess") ↔ `InvoiceExtractionService` fallbacks | Number, customer and date may be "not found" (null), and each null has a defined outcome: missing number → generated `EXT-…` ID; missing customer/supplier → "Unknown customer/supplier"; missing or invalid date → **hard fail** (`InvoiceExtractionException`) | Either the AI invents values to fill the gap, or a null crashes later with no clear message | Prompt wording + service checks | ✅ |
| 20 | `InvoiceExtractionPrompt` ("never fabricate an invoice number") ↔ `InvoiceId` is the primary key (`CisComplianceDbContext`) ↔ `EfInvoiceRepository.SaveAsync` replaces an invoice with the same ID | An invented number must never collide with a real one | A made-up number that matches a real invoice **silently overwrites that real record, including its human overrides** (audit trail lost) | Prompt wording only; `EXT-` prefix makes generated IDs recognisable | ✅ |
| 21 | `InvoiceExtractionService` creates line IDs (`{invoiceId}-L1`, `-L2`…) ↔ classification joins by `LineId` (#7) | The AI is never asked for line IDs; the service makes them | Without them, classify and save can't match answers to lines | The compiler (`InvoiceLineItemRequest` needs a LineId) | ✅ |
| 22 | Extraction schema `amount_gbp: "number"` ↔ DTO `decimal AmountGbp` ↔ prompt ("amount exactly as printed, no rounding") | Amounts copied exactly, stored as exact decimals | Pennies drift, or the AI "tidies" amounts | Prompt wording + `decimal` type | ✅ |

## Backend: data flow between steps

| # | These must agree… | …on | If they don't | Guarded by | Status |
|---|---|---|---|---|---|
| 7 | `InvoiceClassificationRequest` ↔ `InvoiceClassificationResult` ↔ `EfInvoiceRepository.SaveAsync` | `LineId` (the join key between input and AI output) | Lines can't be matched up, so the save fails | `ClassificationService` throws if the AI drops a line | ✅ |
| 8 | `InvoiceExtractionService` output ↔ `POST /api/classify` input | Both use `InvoiceClassificationRequest` | Extract and classify can't chain together | The compiler (shared type) | ✅ |
| 9 | `StoredLineItemClassification`: `PredictedLabel` ↔ `EffectiveLabel` | Predicted is written once and never changes; only Effective moves on override | Audit trail lost: can't show what the AI originally said | `EfInvoiceRepositoryTests` | ✅ |
| 10 | `OverrideLineRequest` ↔ `InvoicesController` ↔ `OverrideLineAsync` | Client sends label + reason; **server** sets the timestamp; reason can't be blank | Overrides with no reason, or backdated by the caller | Controller `IsNullOrWhiteSpace` check | ✅ |
| 17 | `ClassificationService` loop ↔ `InvoiceClassificationRequest.LineItems` | Loop over the lines **we sent**, not the lines the AI returned | If it looped over the AI's lines, a skipped line would vanish silently and the result would be incomplete with no warning | `ClassificationServiceTests` | ✅ |

## Backend: layers and wiring

| # | These must agree… | …on | If they don't | Guarded by | Status |
|---|---|---|---|---|---|
| 11 | Each `IInterface` ↔ its real class ↔ `Program.cs` / `InfrastructureServiceCollectionExtensions` | Method signatures + DI registration | Missing method: won't compile. Missing registration: error when the app starts or the controller is used | The compiler / startup | ✅ |
| 12 | Repository returns `null` ↔ controller `NotFound()` | "Not found = null", not an exception | Caller gets a 500 instead of a clean 404 | Nothing automatic | ✅ |
| 13 | `ClassificationModelException` (thrown in client + service) ↔ `ClassifyController` catch | One shared error type for "the AI step failed" | AI failures become vague 500s, not 502 | Nothing automatic | ✅ |
| 14 | `IClassificationModelClient` / `IExtractionModelClient` ↔ OpenAI SDK | Interfaces use plain strings/bytes; only the OpenAi*Client classes touch SDK types | Core becomes dependent on OpenAI; switching to Azure means editing Core | Code review | ✅ |
| 23 | `appsettings.json` "Rules" section ↔ `RulesRepositoryOptions` property names (`RulesMarkdownPath`, `RulesIndexPath`) | Exact key names; bound by `GetSection("Rules").Bind(...)` in `InfrastructureServiceCollectionExtensions` | A typo leaves the path empty, so loading the rules fails at the first classification | Nothing automatic | ✅ |
| 24 | `AddSingleton<IRulesRepository, FileRulesRepository>` ↔ `Lazy<Task<RulesData>>` cache in `FileRulesRepository` | One instance for the whole app run, so rules are read once on first use and reused | Editing `cis_rules.md` while running has **no effect until restart**. A **failed** first load (missing file) is cached too, so every later request fails until restart, even after the file is fixed | Nothing automatic | ✅ |
| 25 | `OpenAiOptions.ApiKey` ↔ `dotnet user-secrets` (dev, linked by `UserSecretsId` in `CisCompliance.Api.csproj`) / `OPENAI__ApiKey` env var (elsewhere) ↔ blank-key check in `InfrastructureServiceCollectionExtensions` | The key is **never** in `appsettings.json` (it's in git). Config sources are merged: model from appsettings, key from secrets/env | Key committed to git = leaked secret. Key missing = clear "OpenAI:ApiKey is not configured" error on the **first** classify/extract call (not at app start) | The blank-key check | ✅ |
| 26 | `OpenAiOptions.Model` (`gpt-4o-mini`) ↔ the 95.7% validated accuracy figure (POC) | The model the accuracy was measured on | Changing the model silently invalidates the accuracy figure, same as changing the prompt (#6) | Only re-running the POC | ✅ |
| 27 | Allowed file types in `OpenAiExtractionModelClient` (`application/pdf`, `image/png`, `image/jpeg`) ↔ what the Angular upload screen and `ExtractController` let through | The same set of accepted types | Users can pick a file (e.g. .docx, HEIC) that's only rejected deep in the backend with `InvoiceExtractionException` | Nothing automatic | ✅ backend: `ExtractController.AllowedContentTypes` matches the client's `switch` (400 at the door, client is the backstop) / 🔜 Angular file picker (chunk 15) |
| 28 | `ChatMessageContentPart.CreateFilePart` (marked `[Experimental("OPENAI001")]`, warning silenced by `#pragma`) ↔ OpenAI SDK package version | The experimental API keeping its current shape | A future SDK upgrade may change or remove it, so PDF extraction stops compiling | The compiler (on upgrade) | ✅ |

## Backend: persistence (database)

| # | These must agree… | …on | If they don't | Guarded by | Status |
|---|---|---|---|---|---|
| 29 | `InvoiceEntity` primary key = `InvoiceId` (`CisComplianceDbContext`) ↔ real-world invoice numbers | The invoice number being unique on its own | Invoice numbers are only unique **per supplier**: two suppliers' "INV-1001" share a key, and `SaveAsync` (upsert-by-replace) silently overwrites one with the other, **including its human overrides** | Nothing. Possible fixes: key on supplier + number, or a separate internal ID | ✅ |
| 30 | `RuleCitationEntity` (owned by its line) ↔ `cis_rules_index.json` | The citation stores a **snapshot** of the source details (title, URL, verified) at classification time, not a live link | (This is the safe design) later edits to the rules index don't rewrite old citations, so the audit trail shows what was actually cited | By design | ✅ |
| 31 | Entities + `CisComplianceDbContext` rules ↔ `Migrations/` (`InitialCreate` + `ModelSnapshot`) ↔ the real SQL Server tables | The table shapes (columns, types, keys, indexes) | Change an entity or rule without `dotnet ef migrations add …` and the code and database disagree, so errors at runtime | EF warns about pending model changes; `__EFMigrationsHistory` records what's applied | ✅ |
| 32 | `CisComplianceDbSeeder` line IDs `{id}-L{n}` ↔ the same pattern in `InvoiceExtractionService` | One line-ID format everywhere | Seeded and uploaded invoices would look different in the API and UI | Nothing automatic | ✅ |
| 33 | `CisComplianceDbSeeder` calls `LoadAsync` at startup **only on an empty DB** ↔ `FileRulesRepository`'s "fail on the request, not at startup" intent (#24) | When a missing rules file is first noticed | Fresh clone (empty DB) + missing `cis_rules.md` → fails at **startup**; existing DB → only fails on the first classification. Same fault, two behaviours | Nothing automatic | ✅ |
| 34 | `InvoiceSeedData` rule IDs ↔ `cis_rules_index.json` | Seed data citing real rule IDs | Hand-written seed data **skips the schema's allowed-ID check**, so a typo like "R99" isn't blocked; `CitationResolver` keeps it with `Resolved=false` (the only safety net for seed data). **But the screen hides it:** `joinCitations` filters out unresolved citations and shows "No verified citations", so `Resolved=false` is only visible in the API JSON/Swagger | `Resolved=false` | ✅ |
| 35 | `EfInvoiceRepository` queries: `AsNoTracking()` on reads ↔ tracked load in `OverrideLineAsync` | Read-only queries don't track; the override must | Add `AsNoTracking()` to the override query and `SaveChangesAsync()` has nothing to save, so overrides silently don't persist | 🔜 check whether `EfInvoiceRepositoryTests` re-reads after an override (chunk 11) | ✅ |

## Backend: startup, wiring and hosting

| # | These must agree… | …on | If they don't | Guarded by | Status |
|---|---|---|---|---|---|
| 36 | Service lifetimes in `InfrastructureServiceCollectionExtensions` + `Program.cs` | A **singleton** (one per app) must never depend on a **scoped** service (one per request). DbContext is scoped, so `EfInvoiceRepository` and anything using it must be scoped too | One shared object would hold onto a single request's DbContext forever: shared change tracking across users, stale/disposed connections | ASP.NET's scope validation refuses to start in Development | ✅ |
| 37 | `AddSingleton<IRulesRepository, FileRulesRepository>` ↔ its `Lazy` cache (lifetime view of #24) | The cache only helps if the object lives for the whole app run | Make it scoped: a fresh repository (and empty cache) every request, so both files are re-read on every classification, and rule edits go live silently with no restart | Nothing automatic | ✅ |
| 38 | CORS policy in `Program.cs` (`WithOrigins("http://localhost:4200")`) ↔ Angular dev server port | The exact origin the frontend runs on | Browser blocks every Angular → API call with a CORS error in the console, while Swagger (same origin as the API) still works | Nothing automatic | ✅ (`angular.json` sets no port, so `ng serve` uses the default 4200) |
| 39 | `if (app.Environment.IsDevelopment())` (Swagger + CORS on) ↔ how the app is hosted outside a laptop | Dev-only conveniences | Outside Development: Swagger off (good), but CORS off too, so a separately hosted frontend is blocked unless it shares the API's address or a production CORS policy is added | Nothing; a deployment gap to raise | ✅ |
| 40 | `ConnectionStrings:CisComplianceDb` (`Trusted_Connection=True`, `TrustServerCertificate=True`) ↔ the environment it runs in | Local SQL Express: Windows login (no password in git), certificate check skipped | Fine on a laptop; in production you'd want a service identity / managed identity and certificate checking on | Nothing automatic | ✅ |
| 41 | `Program.cs` startup block (`MigrateAsync` + `SeedIfEmptyAsync`, outside the dev-only `if`) ↔ deployment process | The database is migrated (and seeded if empty) every time the app starts, in every environment | Convenient for a demo; many firms prefer migrations as a separate controlled deploy step so a restart never changes the schema | By design | ✅ |

## Backend: controllers (the HTTP layer)

| # | These must agree… | …on | If they don't | Guarded by | Status |
|---|---|---|---|---|---|
| 42 | `[Route("api/[controller]")]` + class names (`InvoicesController` → `/api/invoices`, `ClassifyController` → `/api/classify`, `ExtractController` → `/api/extract`, `HealthController` → `/api/health`) ↔ URLs in Angular's `*-api.service.ts` | The URL is the class name minus "Controller" | Rename a controller class and its URL changes silently, so every Angular call to it 404s | Nothing automatic | ✅ (Angular services call `/invoices`, `/classify`, `/extract`) |
| 43 | `ClassifyController`: `try/catch` only around `ClassificationModelException`, **not** around `SaveAsync` | A save failure must surface | Catching it would hide that an already-paid-for AI result was never recorded. Deliberately left uncaught → **500** | By design (commented) | ✅ |
| 44 | `InvoiceExtractionException` (thrown for OpenAI failures **and** document problems: no lines, no/invalid date) ↔ `ExtractController` → **502** | One exception type, one status code | Document problems are the caller's input, not an outside service failing; **422** would describe them more honestly than 502 | Nothing; a design point to raise | ✅ |
| 45 | `[RequestSizeLimit(15 MB)]` on `ExtractController` ↔ ASP.NET/Kestrel's ~28.6 MB default ↔ any limit in the Angular upload screen | The maximum upload size | Bigger files are rejected by ASP.NET before the method runs (**413**); if the frontend allows larger files the user only finds out after uploading | Attribute | ✅ / 🔜 Angular side (chunk 15) |
| 46 | `ExtractController` checks `file.ContentType` (what the **browser says** the file is) ↔ the file's real contents | Declared type = real type | A renamed file (e.g. `.exe` → `.pdf`) passes the check; harmless here because OpenAI rejects it, but stricter apps check the file's first bytes | Nothing | ✅ |
| 47 | `HealthController` (`GET /api/health` → `{"status":"ok"}`) ↔ whatever monitors the app (hosting platform, uptime checks, deploy scripts) | "Healthy" meaning the app can do its job | It only proves the web server is running: SQL Server, rules files or OpenAI can all be broken while it says "ok". ASP.NET's health-check feature could add a DB check | Nothing | ✅ |
| 48 | `ClassifyController` (no line items → **400**) ↔ `InvoiceExtractionService` (no line items → exception) | An invoice must have at least one line | (Double guard) an empty invoice from extraction fails early; one sent straight to classify is rejected before any AI cost | Both checks | ✅ |

## Frontend: startup and routing

| # | These must agree… | …on | If they don't | Guarded by | Status |
|---|---|---|---|---|---|
| 49 | `provideAppInitializer` in `app.config.ts` (loads all invoices via `InvoiceStore.loadInvoices` → `GET /api/invoices` before the first page shows) ↔ `invoiceExistsGuard` (checks "does this ID exist?" instantly, without waiting) | The data is always loaded before any route or guard runs | If the guard ran first, every detail link would bounce to the grid. And if the backend is down at startup, the store is empty, so every detail link bounces anyway | The initializer (commented in both files) | ✅ |
| 50 | Paths in `app.routes.ts` (`dashboard`, `invoices`, `invoices/:id`, `upload`) ↔ every `routerLink` (`app.html` nav, links inside pages) | The exact path strings | Rename a route and its links quietly fall through to the `'**'` catch-all, landing on the dashboard with no error | Nothing automatic | ✅ / 🔜 links inside pages (chunk 15) |
| 51 | Route order in `app.routes.ts` ↔ the `'**'` wildcard | Routes match top-down, first match wins, so `'**'` must stay last | Move it up and it swallows every URL: every page becomes the dashboard | Nothing automatic | ✅ |
| 52 | `withComponentInputBinding()` in `app.config.ts` ↔ route parameter `:id` ↔ an input named `id` on `InvoiceDetailComponent` | The parameter name | Rename `:id` (or the input) on one side only and the detail page gets no ID | Nothing automatic | ✅ / 🔜 confirm the input in chunk 15 |

## Frontend ↔ backend (the API boundary)

| # | These must agree… | …on | If they don't | Guarded by | Status |
|---|---|---|---|---|---|
| 53 | Hand-written TS interfaces in `core/models/` (`StoredInvoiceDto`, `ClassifyRequest`, `ClassifyResponse`…) ↔ the C# models' JSON (camelCase) | Every field name and type | **Nothing checks this automatically.** Rename a C# property and the frontend still compiles; the field just arrives as `undefined` at runtime. (The comment in `classify-api.model.ts` claiming a compile error is wrong.) Fix: generate the TS types from the backend's Swagger/OpenAPI description | Nothing | ✅ |
| 54 | C# `decimal AmountGbp` ↔ JSON number ↔ TS `number` (a double) | Exact pounds and pence | Single amounts display fine, but frontend **arithmetic** (summing totals) can pick up floating-point errors like 0.1 + 0.2 = 0.30000000000000004 | Confirmed: `invoice-calculations.ts` sums with `+`. Invisible at this scale (the `gbp` pipe rounds to pence); for filings/exports, do the maths in integer pence | ✅ |
| 55 | `API_BASE_URL = 'http://localhost:5142/api'` in `core/config/app-config.ts` ↔ the API's port in `launchSettings.json` | Where the backend lives | Change the API port (or deploy anywhere) and every call fails. `localhost` is hard-coded; Angular normally uses per-environment config files for this | Nothing | ✅ |
| 56 | `extract-api.service.ts`: `formData.append('file', …)` ↔ `ExtractController`: `[FromForm] IFormFile file` | The form field name `file` | Rename either side and the backend sees no file → **400** "A file is required." | Nothing automatic | ✅ |
| 57 | `invoice-api.service.ts` PATCH body `{ newLabel, reason }` ↔ `OverrideLineRequest(NewLabel, Reason)` | Property names (JSON binding ignores case) and `newLabel` being a valid `ApiLabel` | A renamed field arrives empty: missing reason → **400**; bad/missing label → model validation error | `ApiLabel` type + controller check | ✅ |
| 58 | `extract-api.model.ts`: `type ExtractResponse = ClassifyRequest` ↔ backend #8 (ExtractController returns the exact type ClassifyController accepts) | One definition, two names | Two hand-written copies could drift apart; the alias makes that impossible on the frontend | Type alias | ✅ |
| 59 | Backend `GET /api/invoices/{id}` ↔ frontend usage | — | **Unused by the app**: the frontend loads all invoices once (#49) and finds one in memory. Only reachable via Swagger. Fine, but worth knowing if asked "what calls this?" | — | ✅ |
| 60 | Two frontend shapes: API DTOs (`classify-api.model.ts`, `stored-invoice.model.ts`: `'Construction'`, `amountGbp`, predicted + effective labels) ↔ display shape (`invoice.model.ts`, ported from the mockup: `'construction'`, `amount`, one `classification`) ↔ the mappers in `core/utils/` | The mapper translating every field correctly | A missed or wrong mapping shows wrong data on screen with no error. **Answered:** `stored-invoice-mapper` shows `effectiveLabel` and **drops `predictedLabel`**, so the screen shows *that* a line was overridden and why, but not what the AI originally said; `confidence` and `reasoning` stay the AI's (they describe the predicted label) | Nothing | ✅ |
| 61 | Angular API services (no error handling, by design) ↔ `InvoiceStore` (decides what failures mean) | Who handles errors | If the store doesn't handle an error, a failed call is silently ignored or crashes a page | Partly: the store catches every error (startup → empty list + `loadErrorSig`; uploads → per-file error rows; override → `saveErrorSig`). **But no page displays `loadError`**, so a down API looks like an empty app with no explanation | ✅ |

## Frontend: mappers, calculations and the store

| # | These must agree… | …on | If they don't | Guarded by | Status |
|---|---|---|---|---|---|
| 62 | `cis_rules.md` rule **R11** (materials are Construction but *not* subject to deduction; flagged only in reasoning text) ↔ `buildDashboardAggregates`: `deductionGbp = constructionAll × 20%` | What the deduction is taken from | The dashboard deduction includes materials, so it **overstates**; the 20% rate is also fixed (real CIS: 0% gross / 20% registered / 30% unregistered). Nothing in the data separates labour from materials | **Fixed (label):** card relabelled as an upper bound and the unbacked "verified subcontractor rate" claim removed. The calculation itself is unchanged | ✅ |
| 63 | Invoice status in `computeInvoice` ↔ override behaviour ↔ dashboard review list (`reviewRows`, `needsReviewCount`) | An invoice is "Reviewed" only when no unresolved low-confidence lines remain | Previously **any** override marked the whole invoice Reviewed, dropping it off the review list with unchecked lines | **Fixed:** status uses low **and** not-overridden lines; the AI-confidence display keeps its own count. Gap remains: no "confirm" action, so agreeing with the AI can't be recorded | ✅ |
| 64 | `mergeClassification` (frontend) ↔ `ClassificationService` loop (#17) ↔ `SaveAsync` join (#7) | Join AI answers to the lines that were sent, by `lineId`; fail if one is missing | The same safeguard exists in three places; if any one drops it, an incomplete invoice could be shown or saved | Each throws on a missing line | ✅ |
| 65 | Display `Invoice.id` (lowercased by the mappers, for URLs) ↔ `Invoice.ref` (original uppercase) ↔ the API's `InvoiceId` | Which spelling goes where | Send `id` to the API and it looks for `kgc-3301` instead of `KGC-3301`, a possible 404 depending on database case settings. `saveEdit` correctly sends `ref` | Comment in `saveEdit` | ✅ |
| 66 | `poolSig = signal(UPLOAD_POOL)` (resets on every page load) ↔ `processPoolInvoices` appending (`[...list, ...new]`) ↔ `SaveAsync` upsert-by-replace (#20) | A sample already classified and saved should not be processed again | After a refresh, re-processing a saved sample: a **second paid AI call**, `SaveAsync` **wipes its overrides**, and the list shows a **duplicate** until reload. Three reasonable pieces, one real bug | Nothing. Fixes: filter the pool against loaded invoices; replace (not append) in the store; backend refuses to overwrite invoices with overrides | ✅ (known issue) |
| 67 | `processUploadedFiles`: `forkJoin` over every file at once ↔ OpenAI rate limits | How many AI calls run at the same time | 50 files = up to 100 simultaneous calls (extract + classify each) → 429 errors. Per-file `catchError` keeps them as error rows, but the batch partly fails | Nothing. Fix: cap concurrency + retry with backoff | ✅ |
| 68 | `saveEdit` (replaces the invoice with the server's returned version) vs processing (appends) | How the store updates its list | `saveEdit` shows exactly what was saved (good). Processing never replaces, so it can duplicate (#66) | — | ✅ |

## Backend ↔ outside world (formats)

| # | These must agree… | …on | If they don't | Guarded by | Status |
|---|---|---|---|---|---|
| 15 | `JsonStringEnumConverter` on enums ↔ API JSON ↔ Angular models | Labels sent as text (`"Construction"`), not numbers | Frontend receives `0`/`1` | Nothing automatic | ✅ (Angular: `ApiLabel = 'Construction' \| 'Services'`, `ApiConfidence = 'High' \| 'Low'`) |
| 16 | `HasConversion<string>()` in `CisComplianceDbContext` ↔ SQL columns | Labels stored as readable text | DB holds numbers, unreadable to a reviewer in SSMS | Migration | ✅ |

---

## Key flows explained

### `ClassificationService.ClassifyAsync`: step by step

The "manager" method. Input: an `InvoiceClassificationRequest`. Output: an `InvoiceClassificationResult`.

1. **Load the rules.** `_rulesRepository.LoadAsync()` → a `RulesData` package (via `IRulesRepository`, really `FileRulesRepository`). It holds three things: `RulesText` (from `cis_rules.md`), `RuleIds` and `RulesById` (both from `cis_rules_index.json`).

2. **Build the system prompt** (the AI's standing instructions). `ClassificationPrompt.BuildSystemPrompt(rules.RulesText)` takes the fixed instructions template (ported word for word from the POC) and swaps the full rules text in at `{rules_text}`. Meaning: *"Here are the CIS rules and exactly how to reason with them."*

3. **Build the user message** (the invoice to classify). `ClassificationPrompt.BuildUserMessage(request)` writes out only what a real invoice shows (`invoice_id`, `supplier`, `customer`, `date`, and per line `line_id`, `description`, `amount_gbp`) as indented JSON, starting *"Classify every line item on this invoice:"*.

4. **Build the answer template (schema).** `ClassificationSchemaBuilder.Build(rules.RuleIds)` produces the strict JSON schema: required fields, `reasoning` **before** `label`, allowed labels (`Construction`/`Services`), allowed confidence (`high`/`low`), and allowed rule IDs (from `RuleIds`). OpenAI is forced to reply in exactly this shape.

5. **Call the AI.** `_modelClient.GetClassificationCompletionAsync(systemPrompt, userMessage, schema, SchemaName)` (via `IClassificationModelClient`, really `OpenAiClassificationModelClient`). It returns the AI's reply as **raw text** (a JSON string). If OpenAI itself fails, the client has already turned that into a `ClassificationModelException`.

6. **Parse the reply into a DTO.** `JsonSerializer.Deserialize<ModelResponseDto>(raw)` turns the text into C# objects.
   - Doesn't fit the expected shape (`JsonException`) → throw `ClassificationModelException` ("did not match the expected schema").
   - Comes back `null` → throw `ClassificationModelException` ("empty response").

7. **Index the AI's answers by line ID.** `parsed.LineItems.ToDictionary(li => li.LineId)` gives a lookup table, so each answer can be found instantly by its `LineId`.

8. **Loop over every line *we submitted*** (`request.LineItems`, **not** the AI's list). For each one:
   - **a. Find its answer.** `byLineId.TryGetValue(requested.LineId, …)`. Missing → throw `ClassificationModelException` ("did not return a classification for line item …"). **Fail loudly, never return a silently incomplete result.** Extra lines the AI invented are simply ignored.
   - **b. Resolve citations.** `CitationResolver.Resolve(predicted.RuleIds, rules.RulesById)` looks up each cited rule ID in *our* rules index and attaches the HMRC source details. The AI never supplies the source itself. Unknown IDs are kept with `Resolved=false`.
   - **c. Check and convert label + confidence.** `ParseLabel` / `ParseConfidence` turn the AI's strings into the enums. Anything other than `Construction`/`Services` or `high`/`low` → throw `ClassificationModelException` with a clear message.
   - **d. Build the clean model.** `new LineItemClassification(LineId, Label, Confidence, Reasoning, Citations)`, added to the results list.

9. **Return the result.** `new InvoiceClassificationResult(request.InvoiceId, results)`. Back in `ClassifyController`, this is saved with `SaveAsync(request, result)` (joined by `LineId`) and returned to the caller. Any `ClassificationModelException` along the way becomes a **502** in the controller.

**One-line version:** load rules → build prompt + invoice message + schema → call AI → parse → for every submitted line: find answer (or fail), resolve citations, check label/confidence → return result.

### `InvoiceExtractionService.ExtractAsync`: step by step

The "manager" for reading an uploaded invoice. Called by `ExtractController` (the entry point). Input: the file (`fileBytes`, `mediaType`, `fileName`). Output: an `InvoiceClassificationRequest`, ready to send to classify. **Saves nothing.**

1. **Build the answer template (schema).** `InvoiceExtractionSchemaBuilder.Build()` takes no parameters, because the fields never change. `invoice_number`, `customer` and `date` are typed `["string","null"]`, so the AI can say "not found" (strict mode makes every field required, so "missing" is written as `null`).

2. **Call the AI with the file.** `_modelClient.GetExtractionCompletionAsync(SystemPrompt, UserInstruction, fileBytes, mediaType, fileName, schema, SchemaName)` (via `IExtractionModelClient`, really `OpenAiExtractionModelClient`). The prompts are fixed constants from `InvoiceExtractionPrompt`: no `{rules_text}`, because this job is reading a document, not applying CIS rules. It returns the AI's reply as **raw text**.

3. **Parse the reply into a DTO.** `JsonSerializer.Deserialize<ExtractionResponseDto>(raw)`.
   - Doesn't fit the shape (`JsonException`) → throw `InvoiceExtractionException`.
   - Comes back `null` → throw `InvoiceExtractionException` ("empty response").

4. **Check there's something to classify.** No line items → throw `InvoiceExtractionException` ("did not contain any recognizable invoice line items").

5. **Check the date: hard fail if missing or invalid.** Must be present and a real `yyyy-MM-dd` date (`DateOnly.TryParseExact`). Otherwise throw. **Why not just use today's date?** The date drives sort order and dashboard totals; a made-up date would quietly corrupt them with nothing to show it's wrong. Failing loudly beats being quietly wrong.

6. **Fill the gaps that are safe to fill.**
   - **Invoice number** missing → generate `EXT-{yyyyMMddHHmmss}-{6 random chars}`. The `EXT-` prefix shows at a glance it wasn't read off the document. (Never let the AI invent one: a fake number matching a real invoice would overwrite it. See contract #20.)
   - **Supplier / customer** blank → `"Unknown supplier"` / `"Unknown customer"`. These are only cosmetic if wrong.

7. **Create the line IDs.** Each line becomes `new InvoiceLineItemRequest("{invoiceId}-L{n}", description, amount)`. The AI is never asked for line IDs. These are the keys classify and save will join on (contract #21).

8. **Return the request.** `new InvoiceClassificationRequest(invoiceId, supplier, customer, date, lineItems)`. This is exactly the shape `POST /api/classify` accepts, so the frontend can send it straight on.

**One-line version:** schema → call AI with file → parse → no lines or bad date = fail → fill safe gaps (EXT- ID, "Unknown…") → create line IDs → return a request ready for classify.

**Fail vs fill, the rule behind step 5–6:** fill a gap only when a wrong value is harmless and visibly marked (`EXT-`, "Unknown…"). Fail when a wrong value would silently corrupt something downstream (date).

---

### How one classify request gets its objects (the DI chain)

Nothing below is created with `new` by app code: the DI container builds the whole tree from `InfrastructureServiceCollectionExtensions` + `Program.cs`.

```
ClassifyController needs IClassificationService         → ClassificationService           (scoped, Program.cs)
  ClassificationService needs IRulesRepository           → FileRulesRepository             (singleton)
    which needs IOptions<RulesRepositoryOptions>         → "Rules" section + full paths (contentRootPath)
  ClassificationService needs IClassificationModelClient → OpenAiClassificationModelClient (singleton)
    which needs ChatClient                               → factory recipe: reads OpenAiOptions, checks ApiKey (singleton)
ClassifyController needs IInvoiceRepository              → EfInvoiceRepository             (scoped)
  which needs CisComplianceDbContext                     → SQL Server via ConnectionStrings:CisComplianceDb (scoped)
```

**Singleton** = one object for the whole app run. **Scoped** = a fresh one per HTTP request (required for the DbContext, which tracks changes).

---

## HTTP status codes in this app

| Code | Means | In this app |
|---|---|---|
| **200** OK | worked | normal responses |
| **400** Bad Request | *you* (the caller) sent something bad | no line items; blank override reason |
| **413** Payload Too Large | the upload is bigger than allowed | `/api/extract` over 15 MB; ASP.NET rejects it before the controller runs |
| **404** Not Found | the thing you asked for doesn't exist | wrong invoice or line ID (repository returns `null` → controller `NotFound()`) |
| **422** Unprocessable Entity | request understood, but this content can't be processed | *not used yet*; would suit extraction document problems (no date/lines) that currently return 502 (#44) |
| **500** Internal Server Error | *our* code broke unexpectedly | an uncaught crash, e.g. a schema/DTO name mismatch crashing `CitationResolver` |
| **502** Bad Gateway | an *outside service* failed or gave junk | OpenAI down, or an unusable AI answer (`ClassificationModelException` → caught in `ClassifyController`) |

**Rule of thumb:** 4xx = the caller's fault, 5xx = ours. 502 specifically means "something we depend on let us down".

---

## Domain logic to know well

Not file-to-file contracts, but the CIS reasoning the code is built around. Expect a tax partner to probe these.

### The 3-step classification order (`ClassificationPrompt.cs`)

1. **Exclusions first.** Does the line match a named exclusion? R9 (facilities / site-support) or R10's five: signage, seating/blinds/shutters, security systems, telecoms wiring, carpet fitting. A word like "services" in the description doesn't make it an R9 exclusion by itself; check what the line actually describes doing.
2. **Override check: the line's *own* wording must signal it.** An exclusion can be overridden if the work is part of a bigger construction contract (rules R2/R12). **But** the signal has to be in *that line's own description* ("as part of the wider fit-out contract…"). Other construction lines on the same invoice are **not enough by themselves**, because one invoice can bundle several unrelated jobs from the same supplier. *"Sharing an invoice is not the same as sharing a contract."* Sibling lines only **back up** an override that the line's own wording already signals.
3. **Inclusions last.** Only fall back to general construction rules (R1, R3) once you've confirmed the line isn't an exclusion.

**Why it matters:** this is how the prompt handles the POC's "invoice-level context" problem. Other lines are supporting evidence, never the reason on their own.

**Related:** genuinely ambiguous wording → R13: give the best answer, name in the reasoning what fact would change it, and set confidence to **low**.

---

## Coming up (add as we reach them)

- ✅ Entities ↔ `CisComplianceDbContext` ↔ Migrations: see #31
- ✅ `appsettings.json` keys ↔ options classes: Rules (#23) and OpenAI (#25, #26) done; see the binding itself in chunk 9
- ✅ Controller routes: see #42 (confirm the Angular `*-api.service.ts` URLs in chunk 13)
- ✅ C# `StoredInvoice` ↔ Angular `stored-invoice.model.ts`: fields line up today, but nothing enforces it (#53)
- ✅ Mappers: API shape ↔ display shape: see #60, #64, #65
- ✅ `InvoiceStore` error handling: see #61 (load error never displayed)
- ✅ `app.routes.ts` ↔ `routerLink`s: see #50, #51 (links inside pages to confirm in chunk 15)
- ✅ CORS origin ↔ Angular dev server port: see #38 (confirmed: default 4200)

---

## "What breaks if…?" drill bank

1. Someone renames `rule_ids` to `ruleIds` in the schema builder only. What happens, and where does it show up?
2. You add `Ambiguous` to `ClassificationLabel`. Name every file that must change before it works end to end.
3. A new rule `R14` is added to `cis_rules.md` but not to `cis_rules_index.json`. Can the AI cite it? What does the reviewer see?
4. The AI returns 3 classifications for a 4-line invoice. Which file notices, and what status code does the caller get?
5. `ExtractController` is changed to return a different shape. What else breaks?
6. An invoice has 3 groundworks lines and a 4th line "Installation of illuminated shopfront signage, unit 12". Construction or Services, and why? What if line 4 said "…as part of the wider car park redevelopment contract"?
7. An uploaded PDF has no invoice number, and the AI ignores its instructions and invents `KGC-3301`, which already exists in the database with a human override on line 2. What happens to the real record?
8. An uploaded invoice has no date printed on it. What does the caller get, and why didn't the developer just use today's date?
9. The app starts with `cis_rules.md` missing. You notice, put the file back, and try again. Does classification work now? Why or why not, and what fixes it?
10. Someone edits a rule's wording in `cis_rules.md` while the app is running. When does the AI start using the new wording?
11. A new developer clones the repo onto a fresh PC and runs the app. The dashboard loads fine, but the first upload fails. What's the error and what did they forget?
12. A user uploads an iPhone photo of an invoice (HEIC format). Where exactly does it get rejected, and with what exception?
13. Supplier A and Supplier B both send an invoice numbered "INV-1001". A's has a human override on line 2. B's is uploaded and classified. What happens to A's invoice, and which line of code does it?
14. You delete all 8 demo invoices from the database and restart the app. What happens, and why?
15. Someone "optimises" `OverrideLineAsync` by adding `.AsNoTracking()` to its query. The PATCH still returns 200 with the new label. What's actually wrong?
16. You add a `Notes` property to `InvoiceLineEntity` and run the app without doing anything else. What goes wrong, and what step was missed?
17. The Angular app shows a red CORS error on every call, but every endpoint works in Swagger. What's going on, and which file do you check?
18. Someone changes `FileRulesRepository` to `AddScoped`. Nothing breaks. What got worse, and what behaviour changed?
19. The app is deployed with `ASPNETCORE_ENVIRONMENT=Production` and the frontend on a different domain. What stops working, and why?
20. Someone renames `ClassifyController` to `ClassificationController`. The backend builds and Swagger works. What breaks, and where?
21. During classification, OpenAI answers fine but SQL Server is down. What status code does the caller get, and why didn't the developer catch that error?
22. A user uploads a 20 MB scan. What happens, which line causes it, and does the controller's code run at all?
23. The monitoring dashboard shows `/api/health` green all day, yet every classification fails. Name two things that could be wrong.
24. You start the Angular app but forgot to start the API. What do you see on the dashboard, and what happens when you click into an invoice?
25. Someone moves `{ path: '**', redirectTo: 'dashboard' }` to the top of the routes list. What does every page now show?
26. A teammate renames the route `invoices/:id` to `invoices/:invoiceId`. Nothing errors. What stops working?
27. A backend developer renames `EffectiveLabel` to `FinalLabel` in `StoredLineItemClassification`. Everything builds, backend and frontend. What happens on screen, and why didn't TypeScript catch it?
28. Someone changes `formData.append('file', …)` to `formData.append('invoice', …)`. What does the upload screen get back, and from which line?
29. The API is moved to port 5200 in `launchSettings.json`. Which frontend file must change, what happens if you forget, and does the CORS policy need changing too? (Careful: CORS names the *Angular* origin, not the API's.)
30. An interviewer asks "which frontend code calls `GET /api/invoices/{id}`?" What's the honest answer, and why?
31. An invoice has 3 low-confidence lines and you override 1. What status does it show now, and what did it show before the fix? Why does the AI-confidence badge still say "3 flagged"?
32. A tax partner asks how the dashboard's CIS deduction is worked out. What do you say, and what's wrong with the original figure (hint: rule R11 and the rate)?
33. You classify sample `INV-2026-0009`, override a line, refresh the browser, and click Process again. List everything that happens, frontend and backend.
34. A reviewer opens an overridden line. Can they see what the AI originally said? Which file decides that?
35. The API is down when the app starts. What does the user see, and where is the reason stored?
