using System.Xml.Serialization;

namespace api.Repositories.DmrDatasets.Dtos.Xml;

/// <summary>Maps &lt;ns:KoeretoejBlokeringAarsagListeStruktur&gt;, nested inside
/// <see cref="KoeretoejOplysningGrundStrukturXml"/>. Written to the <c>KoeretoejBlokeringAarsag</c> child
/// table — see Documents/DmrDatasets.md.</summary>
[XmlType(Namespace = DmrXmlNamespace.Value)]
public sealed class KoeretoejBlokeringAarsagListeStrukturXml
{
    [XmlElement("KoeretoejBlokeringAarsagListe")]
    public KoeretoejBlokeringAarsagListeXml? KoeretoejBlokeringAarsagListe { get; set; }
}
