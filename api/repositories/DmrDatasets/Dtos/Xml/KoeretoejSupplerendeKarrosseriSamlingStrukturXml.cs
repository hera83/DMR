using System.Xml.Serialization;

namespace api.Repositories.DmrDatasets.Dtos.Xml;

/// <summary>Maps &lt;ns:KoeretoejSupplerendeKarrosseriSamlingStruktur&gt;, nested inside
/// <see cref="KoeretoejOplysningGrundStrukturXml"/>. Written to the <c>KoeretoejSupplerendeKarrosseri</c>
/// child table — see Documents/DmrDatasets.md.</summary>
[XmlType(Namespace = DmrXmlNamespace.Value)]
public sealed class KoeretoejSupplerendeKarrosseriSamlingStrukturXml
{
    [XmlElement("KoeretoejSupplerendeKarrosseriSamling")]
    public List<KoeretoejSupplerendeKarrosseriSamlingItemXml>? KoeretoejSupplerendeKarrosseriSamling { get; set; }
}
