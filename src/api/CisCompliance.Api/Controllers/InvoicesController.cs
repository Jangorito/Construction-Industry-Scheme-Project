using CisCompliance.Core.Abstractions;
using CisCompliance.Core.Models;
using Microsoft.AspNetCore.Mvc;

namespace CisCompliance.Api.Controllers;

// Summary:
// Front desk for invoice data: receives HTTP requests and hands the work to
// IInvoiceRepository (no business logic here).
// E.G. OverrideLine (PATCH) calls OverrideLineAsync. 
// The front desk hands work down to the specialist

// GET   /api/invoices                                   → GetAllAsync  → 200
// GET   /api/invoices/{id}                              → GetByIdAsync → 200,
//                                                         or 404 if null
// PATCH /api/invoices/{invoiceId}/lines/{lineId}/override
//       IDs from the URL, { newLabel, reason } from the JSON body.
//       Blank reason → 400 (audit trail needs a reason); reason is trimmed;
//       → OverrideLineAsync → 200 with the updated invoice, or 404 if null.

// Turns the repository's null into 404, so Core stays free of HTTP concepts.

[ApiController]
[Route("api/[controller]")]
public class InvoicesController : ControllerBase
{
    private readonly IInvoiceRepository _repository;

    public InvoicesController(IInvoiceRepository repository)
    {
        _repository = repository;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<StoredInvoice>>> GetAll(CancellationToken cancellationToken)
        => Ok(await _repository.GetAllAsync(cancellationToken));

    [HttpGet("{id}")]
    public async Task<ActionResult<StoredInvoice>> GetById(string id, CancellationToken cancellationToken)
    {
        var invoice = await _repository.GetByIdAsync(id, cancellationToken);
        return invoice is null ? NotFound() : Ok(invoice);
    }

    [HttpPatch("{invoiceId}/lines/{lineId}/override")]
    public async Task<ActionResult<StoredInvoice>> OverrideLine(
        string invoiceId, string lineId, [FromBody] OverrideLineRequest body, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(body.Reason))
        {
            return BadRequest("A reason is required to override a line's classification.");
        }

        var updated = await _repository.OverrideLineAsync(invoiceId, lineId, body.NewLabel, body.Reason.Trim(), cancellationToken);
        return updated is null ? NotFound() : Ok(updated);
    }
}
