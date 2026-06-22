namespace Shared.SeedData.Models;

public enum InvoiceStatus
{
    Draft,
    Sent,
    Paid
}

/// <summary>A single line on an invoice, aggregating one person's time for the period.</summary>
public sealed class SeedInvoiceLine
{
    public required string PersonId { get; init; }
    public required string PersonName { get; init; }
    public required decimal Hours { get; init; }
    public required decimal Rate { get; init; }

    public decimal Amount => Math.Round(Hours * Rate, 2);
}

/// <summary>A customer invoice for a matter over a billing period, derived from time entries.</summary>
public sealed class SeedInvoice
{
    public required string Id { get; init; }
    public required string ClientId { get; init; }
    public required string MatterId { get; init; }
    public required DateOnly PeriodStart { get; init; }
    public required DateOnly PeriodEnd { get; init; }
    public required InvoiceStatus Status { get; init; }
    public required List<SeedInvoiceLine> Lines { get; init; }

    public decimal Total => Math.Round(Lines.Sum(l => l.Amount), 2);
}
