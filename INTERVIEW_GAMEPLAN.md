# Interview Game Plan (night before)

Rule for tonight: **no new code.** Explaining a bug you found, with a fix plan, impresses more than a rushed late-night fix that might break the demo. The two fixes already in git (review status, deduction label) are the "found it, fixed it" proof.

---

## Tonight (~2 hours, then sleep)

### 1. Narrate the three flows out loud (30 min)
No files open. Use the step-by-steps in `CODEBASE_CONTRACTS.md` to check yourself.

- **Startup:** `app.config` initializer → `InvoiceStore.loadInvoices` → `GET /api/invoices` → `InvoicesController` → `EfInvoiceRepository` → SQL Server → `stored-invoice-mapper` → screen.
- **Upload:** file → `POST /api/extract` → `InvoiceExtractionService` → OpenAI → `InvoiceClassificationRequest` → `POST /api/classify` → `ClassificationService` (rules → prompt → schema → AI → checks → citations) → `SaveAsync` → back to the store.
- **Override:** PATCH → blank-reason check (400) → `OverrideLineAsync` (PredictedLabel untouched, EffectiveLabel changes) → audit trail.

### 2. Scalability talking points (30 min): see section below
### 3. Token-usage monitoring design (20 min): see section below

### 4. "Known issues" list: best 5, one breath each (15 min)
1. **Deduction card counted materials** (contradicted rule R11 in `cis_rules.md`). **Fixed:** relabelled as an upper bound.
2. **One override marked a whole invoice "Reviewed"**, hiding unchecked low-confidence lines. **Fixed:** only unresolved low-confidence lines count; AI-confidence display kept separate.
3. **Invoice number as primary key** collides across suppliers (two "INV-1001"s), and `SaveAsync` replaces by ID → overwrites, wiping human overrides.
4. **The screen hides the AI's original label**: `stored-invoice-mapper` keeps only `effectiveLabel`, so the audit trail is in the DB/API but only half visible to a reviewer.
5. **Re-processing a sample after refresh**: the pool resets, so a second paid AI call is made, `SaveAsync` wipes overrides, and the store appends a duplicate.

### Tomorrow morning
15 minutes on the "What breaks if…?" drill bank in `CODEBASE_CONTRACTS.md`. No new code.

---

## Scalability: where *this* app would strain

| Where it strains (in this code) | Why | What you'd do |
|---|---|---|
| `POST /api/classify` waits for OpenAI | Each request holds a connection for seconds | **Queue it**: return `202 Accepted`, a background worker classifies, the frontend polls or is notified (Azure Service Bus / Storage Queue) |
| Upload batch fires every file at once (`forkJoin` in `invoice-store.ts`) | 50 files = 100 simultaneous AI calls → OpenAI rate limits (429) | Cap concurrency + **retry with backoff** on 429 |
| `GET /api/invoices` returns *everything* | Every invoice, line and citation on every load | **Pagination**; dashboard totals computed in SQL, not the browser |
| Uploads read into memory (`MemoryStream`, up to 15 MB) | Many concurrent uploads → memory pressure | Stream to **Azure Blob Storage** (in the original brief), pass a reference |
| Invoice ID as primary key + `SaveAsync` replace | Collisions/overwrites grow with volume | Internal ID + unique (supplier, number); never overwrite an invoice that has overrides |
| Migrations run on every startup | Several API instances would race | Migrations as a separate deploy step |

**What already scales:** the API is **stateless**. Rules are a singleton cache, the `ChatClient` is shared, the DbContext is per request. So you can run several copies behind a load balancer without code changes.

---

## Token usage

**The key fact:** `ClassificationPrompt` pastes the whole of `cis_rules.md` (~25 KB) into **every** classify call. That's very roughly **6–7k input tokens per invoice before the invoice itself**, so the rules, not the invoices, dominate the token bill.

- **Prompt caching:** OpenAI automatically discounts a long *identical opening* of a prompt. The prompt already puts the fixed rules first and the invoice last, which is well shaped for it. Editing the rules file resets the benefit.
- **Extraction** uses `ChatImageDetailLevel.High` for images: more tokens per image, a deliberate trade for reading small numbers accurately.

### How to monitor it
Today the usage is **thrown away**. OpenAI's response includes token counts (input, output, cached), but both clients return only the reply text.

1. **Capture** usage where the call happens: `OpenAiClassificationModelClient` and `OpenAiExtractionModelClient`.
2. **Record per call:** type (extract/classify), invoice ID, model, input/output/cached tokens, duration, success/failure.
3. **Send it to:**
   - quick: structured logs (`ILogger`) → **Application Insights** (dashboards, alerts on spend)
   - better for a tax firm: a **token-usage table**, so each invoice carries its AI cost next to its audit trail
   - Azure OpenAI also shows token metrics per deployment in **Azure Monitor** out of the box
4. **Design trade-off:** logging *inside* the client changes nothing else. If the *service* needs the numbers (e.g. to save them with the invoice), `IClassificationModelClient` would return text *plus* usage rather than a plain string. That's a deliberate interface change, and the fakes need updating too.

**Line to say:** *"Right now the app can't tell you what any classification cost. The data is in every OpenAI response and we discard it. The first thing I'd add is capturing usage in the two OpenAI clients, keyed by invoice ID."*
