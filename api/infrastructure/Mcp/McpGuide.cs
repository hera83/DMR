using System.Collections.Frozen;
using ModelContextProtocol.Server;

namespace api.Infrastructure.Mcp;

/// <summary>Guiden til MCP-klienten: markdown-filerne i mcp/Guide/, som csproj lægger ind i assembly'en.</summary>
public static class McpGuide
{
    public const string InstructionsTopic = "instructions";
    public const string OverviewTopic = "overview";
    private const string ResourcePrefix = "McpGuide.";
    private const string UriPrefix = "guide://";

    private static readonly FrozenDictionary<string, string> Documents = Load();

    /// <summary>Indholdet af instructions.md. Sendes til klienten som serverens instruktioner.</summary>
    public static string Instructions => Documents.GetValueOrDefault(InstructionsTopic, string.Empty);

    /// <summary>Alle emner undtagen instructions, sorteret.</summary>
    public static IReadOnlyList<string> Topics { get; } =
        [.. Documents.Keys.Where(x => x != InstructionsTopic).Order(StringComparer.Ordinal)];

    public static string? Read(string topic) => Documents.GetValueOrDefault(topic.Trim().ToLowerInvariant());

    /// <summary>Første overskrift (# Titel) i emnet.</summary>
    public static string Title(string topic) =>
        Read(topic)?.Split('\n').FirstOrDefault(x => x.StartsWith("# "))?[2..].Trim() ?? topic;

    /// <summary>Ét resource pr. emne (guide://emne), så brugeren kan vedhæfte guiden i klienten.</summary>
    public static IEnumerable<McpServerResource> CreateResources() => Topics.Select(topic => McpServerResource.Create(
        () => Read(topic) ?? string.Empty,
        new McpServerResourceCreateOptions
        {
            UriTemplate = UriPrefix + topic,
            Name = topic,
            Title = Title(topic),
            MimeType = "text/markdown",
            Description = $"Guide: {Title(topic)}. Samme tekst som get_guide med topic '{topic}'."
        }));

    private static FrozenDictionary<string, string> Load()
    {
        var assembly = typeof(McpGuide).Assembly;
        var documents = new Dictionary<string, string>();
        foreach (var name in assembly.GetManifestResourceNames().Where(x => x.StartsWith(ResourcePrefix) && x.EndsWith(".md")))
        {
            using var stream = assembly.GetManifestResourceStream(name)!;
            using var reader = new StreamReader(stream);
            documents[name[ResourcePrefix.Length..^".md".Length].ToLowerInvariant()] = reader.ReadToEnd();
        }

        return documents.ToFrozenDictionary();
    }
}
