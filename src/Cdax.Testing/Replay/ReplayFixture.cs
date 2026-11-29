using System.Text.Json.Serialization;

namespace Cdax.Testing.Replay;

/// <summary>The kinds of record a transcript replay fixture may hold. The names are generic on purpose.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ReplayKind>))]
public enum ReplayKind
{
    /// <summary>A message posted into a conversation. Its structural key is <c>speaker</c>.</summary>
    [JsonStringEnumMemberName("message")]
    Message,

    /// <summary>A call to a tool. Its structural key is <c>tool</c>.</summary>
    [JsonStringEnumMemberName("tool_call")]
    ToolCall,

    /// <summary>A request sent to a model. Its structural key is <c>model</c>.</summary>
    [JsonStringEnumMemberName("model_request")]
    ModelRequest,

    /// <summary>A response from a model. Its structural key is <c>model</c>.</summary>
    [JsonStringEnumMemberName("model_response")]
    ModelResponse,

    /// <summary>A trigger that started work. Its structural key is <c>actor</c>.</summary>
    [JsonStringEnumMemberName("trigger")]
    Trigger,
}

/// <summary>Per-kind rules: the wire name and the structural keys the comparator checks.</summary>
public static class ReplayKinds
{
    /// <summary>The name used in fixture files.</summary>
    /// <param name="kind">The record kind.</param>
    /// <returns>The lowercase wire name.</returns>
    public static string WireName(this ReplayKind kind) => kind switch
    {
        ReplayKind.Message => "message",
        ReplayKind.ToolCall => "tool_call",
        ReplayKind.ModelRequest => "model_request",
        ReplayKind.ModelResponse => "model_response",
        ReplayKind.Trigger => "trigger",
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };

    /// <summary>
    /// The keys every record of this kind must carry in its <c>keys</c> object, and the only keys the comparator
    /// reads. Ids, timestamps and text are never structural.
    /// </summary>
    /// <param name="kind">The record kind.</param>
    /// <returns>The structural key names for the kind.</returns>
    public static IReadOnlyList<string> StructuralKeys(this ReplayKind kind) => kind switch
    {
        ReplayKind.Message => ["speaker"],
        ReplayKind.ToolCall => ["tool"],
        ReplayKind.ModelRequest => ["model"],
        ReplayKind.ModelResponse => ["model"],
        ReplayKind.Trigger => ["actor"],
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };
}

/// <summary>
/// One record of a transcript. <see cref="Seq"/> is the record's position in the recorded transcript; the loader
/// requires it to rise strictly through the file. <see cref="Id"/>, <see cref="At"/> and <see cref="Text"/> are kept
/// for humans reading a fixture and are never compared.
/// </summary>
public sealed record ReplayRecord(
    [property: JsonPropertyName("seq")] long Seq,
    [property: JsonPropertyName("kind")] ReplayKind Kind,
    [property: JsonPropertyName("keys")] IReadOnlyDictionary<string, string> Keys,
    [property: JsonPropertyName("id")] string? Id = null,
    [property: JsonPropertyName("at")] string? At = null,
    [property: JsonPropertyName("text")] string? Text = null);

/// <summary>A sanitized, ordered transcript: the unit the structural comparator checks.</summary>
public sealed record ReplayFixture(
    [property: JsonPropertyName("format")] int Format,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("records")] IReadOnlyList<ReplayRecord> Records)
{
    /// <summary>The only fixture format this build reads.</summary>
    public const int CurrentFormat = 1;
}
