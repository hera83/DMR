using System.Xml.Serialization;

namespace api.Repositories.DmrDatasets.Dtos.Xml;

/// <summary>Maps &lt;ns:KoeretoejAnvendelseStruktur&gt; — a single vehicle usage code/name pair (e.g.
/// "1 / Privat personkørsel"). Appears once as the vehicle's primary usage directly under &lt;Statistik&gt;,
/// and reused as the item shape inside <see cref="KoeretoejAnvendelseSamlingItemXml"/> when a vehicle has
/// more than one usage. </summary>
[XmlType(Namespace = DmrXmlNamespace.Value)]
public sealed class KoeretoejAnvendelseStrukturXml
{
    [XmlElement("KoeretoejAnvendelseNummer")]
    public int? Nummer { get; set; }

    [XmlElement("KoeretoejAnvendelseNavn")]
    public string? Navn { get; set; }
}
