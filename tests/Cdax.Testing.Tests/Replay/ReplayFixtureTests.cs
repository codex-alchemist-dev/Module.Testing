using Cdax.Testing.Replay;

namespace Cdax.Testing.Tests.Replay;

public sealed class ReplayFixtureTests
{
    private const string _valid = """
        {
          "format": 1,
          "name": "thread",
          "records": [
            { "seq": 1, "kind": "message", "keys": { "speaker": "agent-a" }, "text": "hello" },
            { "seq": 2, "kind": "trigger", "keys": { "actor": "agent-b" } },
            { "seq": 3, "kind": "tool_call", "keys": { "tool": "search" } }
          ]
        }
        """;

    [Fact]
    public void ParsesAValidFixtureInOrder()
    {
        var fixture = ReplayFixtureLoader.Parse(_valid, "inline");

        Assert.Equal(ReplayFixture.CurrentFormat, fixture.Format);
        Assert.Equal("thread", fixture.Name);
        Assert.Equal([1L, 2L, 3L], fixture.Records.Select(r => r.Seq));
        Assert.Equal(ReplayKind.Message, fixture.Records[0].Kind);
    }

    [Fact]
    public void WireNamesAreGenericAndStable()
    {
        Assert.Equal("message", ReplayKind.Message.WireName());
        Assert.Equal("tool_call", ReplayKind.ToolCall.WireName());
        Assert.Equal("model_request", ReplayKind.ModelRequest.WireName());
        Assert.Equal("model_response", ReplayKind.ModelResponse.WireName());
        Assert.Equal("trigger", ReplayKind.Trigger.WireName());
    }

    [Fact]
    public void StructuralKeysNameOnlyWhatTheComparatorReads()
    {
        Assert.Equal(["speaker"], ReplayKind.Message.StructuralKeys());
        Assert.Equal(["actor"], ReplayKind.Trigger.StructuralKeys());
    }

    [Fact]
    public void RejectsUnknownPropertiesAndMalformedJson()
    {
        const string unknown = """{ "format": 1, "name": "x", "records": [], "extra": true }""";
        Assert.ThrowsAny<ReplayFixtureException>(() => ReplayFixtureLoader.Parse(unknown, "inline"));
        Assert.ThrowsAny<ReplayFixtureException>(() => ReplayFixtureLoader.Parse("{ not json", "inline"));
    }

    [Fact]
    public void RejectsARecordThatDoesNotRiseInSequence()
    {
        const string outOfOrder = """
            {
              "format": 1,
              "name": "x",
              "records": [
                { "seq": 2, "kind": "message", "keys": { "speaker": "a" } },
                { "seq": 1, "kind": "message", "keys": { "speaker": "a" } }
              ]
            }
            """;
        Assert.ThrowsAny<ReplayFixtureException>(() => ReplayFixtureLoader.Parse(outOfOrder, "inline"));
    }

    [Fact]
    public void SanitizerRejectsAnEmailAddressInText()
    {
        const string withEmail = """
            { "format": 1, "name": "x", "records": [
              { "seq": 1, "kind": "message", "keys": { "speaker": "a" }, "text": "write to person@example.org" }
            ] }
            """;
        Assert.ThrowsAny<ReplayFixtureException>(() => ReplayFixtureLoader.Parse(withEmail, "inline"));
    }
}
