namespace Quay27.Application.Reports;

/// <summary>
/// Whitelist + alias map for report concerns (Phase 1 foundation).
/// </summary>
public static class ReportConcernCatalog
{
    public const string EndOfDay = "end-of-day";
    public const string Sales = "sales";
    public const string Orders = "orders";
    public const string Products = "products";
    public const string Customers = "customers";
    public const string Suppliers = "suppliers";

    private static readonly Dictionary<string, ReportConcernSpec> Specs = new(StringComparer.OrdinalIgnoreCase)
    {
        [EndOfDay] = new(
            Default: "sales",
            Canonical: new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "sales", "cashflow", "products", "summary",
            },
            Aliases: new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)),
        [Sales] = new(
            Default: "time",
            Canonical: new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "time", "profit", "invoiceDiscount", "returns", "staff",
            },
            Aliases: new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["sales"] = "time",
            }),
        [Orders] = new(
            Default: "byProduct",
            Canonical: new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "byProduct" },
            Aliases: new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["orders"] = "byProduct",
            }),
        [Products] = new(
            Default: "bySale",
            Canonical: new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "bySale" },
            Aliases: new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["products"] = "bySale",
            }),
        [Customers] = new(
            Default: "bySale",
            Canonical: new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "bySale", "profit", "debt", "goodsByCustomer",
            },
            Aliases: new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["customers"] = "bySale",
            }),
        [Suppliers] = new(
            Default: "purchase",
            Canonical: new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "purchase" },
            Aliases: new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["suppliers"] = "purchase",
            }),
    };

    public static string NormalizeConcern(string reportId, string? raw)
    {
        if (!Specs.TryGetValue(reportId.Trim(), out var spec))
            throw new InvalidOperationException($"Báo cáo '{reportId}' không hợp lệ.");

        var key = string.IsNullOrWhiteSpace(raw) ? spec.Default : raw.Trim();
        if (spec.Aliases.TryGetValue(key, out var aliased))
            key = aliased;

        var normalized = key.ToLowerInvariant() switch
        {
            "byproduct" => "byProduct",
            "bysale" => "bySale",
            "invoicediscount" => "invoiceDiscount",
            "goodsbycustomer" => "goodsByCustomer",
            _ => key.ToLowerInvariant(),
        };

        // Preserve known canonical casing
        foreach (var c in spec.Canonical)
        {
            if (string.Equals(c, normalized, StringComparison.OrdinalIgnoreCase)
                || string.Equals(c, key, StringComparison.OrdinalIgnoreCase))
                return c;
        }

        throw new InvalidOperationException(
            $"Mối quan tâm '{raw?.Trim()}' chưa được đặc tả cho báo cáo này.");
    }

    private sealed record ReportConcernSpec(
        string Default,
        HashSet<string> Canonical,
        Dictionary<string, string> Aliases);
}
