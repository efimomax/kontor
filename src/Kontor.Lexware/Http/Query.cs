using System.Globalization;
using System.Text;

namespace Kontor.Lexware.Http;

/// <summary>Small helper to build escaped query strings.</summary>
internal sealed class Query
{
    private readonly StringBuilder _builder = new();

    public Query Add(string name, string? value)
    {
        if (value is null)
        {
            return this;
        }

        _builder.Append(_builder.Length == 0 ? '?' : '&')
            .Append(Uri.EscapeDataString(name))
            .Append('=')
            .Append(Uri.EscapeDataString(value));
        return this;
    }

    public Query Add(string name, bool? value) =>
        value is null ? this : Add(name, value.Value ? "true" : "false");

    public Query Add(string name, int? value) =>
        value is null ? this : Add(name, value.Value.ToString(CultureInfo.InvariantCulture));

    public Query Add(string name, Guid? value) =>
        value is null ? this : Add(name, value.Value.ToString("D"));

    public Query Add(string name, DateOnly? value) =>
        value is null ? this : Add(name, value.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));

    public override string ToString() => _builder.ToString();
}
