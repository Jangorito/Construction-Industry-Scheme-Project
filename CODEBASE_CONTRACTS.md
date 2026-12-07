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
| 1 | `ClassificationSchemaBuilder` ↔ `ModelResponseDto` | JSON field names: `line_id`, `reasoning`, `rule_ids`, `confidence`, `label` | The AI writes one name, the DTO reads another, so that field silently comes back empty | Nothing automatic | ✅ |
| 2 | Schema `enum` values ↔ `ParseLabel` / `ParseConfidence` (in `ClassificationService`) ↔ `ClassificationLabel` / `ConfidenceLevel` enums | Allowed values: `Construction`/`Services`, `high`/`low` | AI's answer is rejected with `ClassificationModelException`, so the caller gets a 502 | `ClassificationServiceTests` (partly) | ✅ |
| 3 | `cis_rules_index.json` → `RulesData.RuleIds` → schema `rule_ids` enum → `RulesData.RulesById` → `CitationResolver` | The set of valid rule IDs | AI can't cite a real rule, or cites one that won't resolve (`Resolved=false`) | `CitationResolverTests` | ✅ |
| 4 | `cis_rules.md` → `RulesData.RulesText` → `{rules_text}` in `ClassificationPrompt` | The rules the AI actually reads | AI classifies without (or with outdated) rules | Nothing automatic | ✅ |
| 5 | Schema field **order** ↔ `ClassificationSchemaBuilderTests` | `reasoning` comes **before** `label` | Label is committed before any reasoning, so the reasoning becomes decorative | `ClassificationSchemaBuilderTests` | ✅ |
| 6 | `ClassificationPrompt` wording ↔ POC validated test set | Exact prompt text (validated at 95.7%) | Behaviour silently changes; accuracy unknown until re-tested | Only re-running the POC | ✅ |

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
| 11 | Each `IInterface` ↔ its real class ↔ `Program.cs` / `InfrastructureServiceCollectionExtensions` | Method signatures + DI registration | Missing method: won't compile. Missing registration: error when the app starts or the controller is used | The compiler / startup | ✅ (wiring 🔜 chunk 9) |
| 12 | Repository returns `null` ↔ controller `NotFound()` | "Not found = null", not an exception | Caller gets a 500 instead of a clean 404 | Nothing automatic | ✅ |
| 13 | `ClassificationModelException` (thrown in client + service) ↔ `ClassifyController` catch | One shared error type for "the AI step failed" | AI failures become vague 500s, not 502 | Nothing automatic | ✅ |
| 14 | `IClassificationModelClient` / `IExtractionModelClient` ↔ OpenAI SDK | Interfaces use plain strings/bytes; only the OpenAi*Client classes touch SDK types | Core becomes dependent on OpenAI; switching to Azure means editing Core | Code review | ✅ |

## Backend ↔ outside world (formats)

| # | These must agree… | …on | If they don't | Guarded by | Status |
|---|---|---|---|---|---|
| 15 | `JsonStringEnumConverter` on enums ↔ API JSON ↔ Angular models | Labels sent as text (`"Construction"`), not numbers | Frontend receives `0`/`1` | Nothing automatic | ✅ / 🔜 verify Angular side (chunk 13) |
| 16 | `HasConversion<string>()` in `CisComplianceDbContext` ↔ SQL columns | Labels stored as readable text | DB holds numbers, unreadable to a reviewer in SSMS | Migration | ✅ / 🔜 chunk 8 |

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

- 🔜 Entities ↔ `CisComplianceDbContext` ↔ Migrations (chunk 8)
- 🔜 `appsettings.json` keys ↔ `OpenAiOptions` / `RulesRepositoryOptions` (chunks 6, 7, 9)
- 🔜 Controller routes ↔ Angular `*-api.service.ts` URLs (chunks 10, 13)
- 🔜 C# `StoredInvoice` ↔ Angular `stored-invoice.model.ts` (chunk 13)
- 🔜 `app.routes.ts` ↔ feature components ↔ `routerLink`s (chunks 12, 15)
- 🔜 CORS origin in `Program.cs` (`localhost:4200`) ↔ Angular dev server port (chunks 9, 12)

---

## "What breaks if…?" drill bank

1. Someone renames `rule_ids` to `ruleIds` in the schema builder only. What happens, and where does it show up?
2. You add `Ambiguous` to `ClassificationLabel`. Name every file that must change before it works end to end.
3. A new rule `R14` is added to `cis_rules.md` but not to `cis_rules_index.json`. Can the AI cite it? What does the reviewer see?
4. The AI returns 3 classifications for a 4-line invoice. Which file notices, and what status code does the caller get?
5. `ExtractController` is changed to return a different shape. What else breaks?
6. An invoice has 3 groundworks lines and a 4th line "Installation of illuminated shopfront signage, unit 12". Construction or Services, and why? What if line 4 said "…as part of the wider car park redevelopment contract"?
