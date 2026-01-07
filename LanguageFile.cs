using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace LoennLangGenerator;

public class LanguageFile
{
    [YamlMember(DefaultValuesHandling = DefaultValuesHandling.OmitNull)]
    public string? ModID { get; set; }
    [YamlMember(DefaultValuesHandling = DefaultValuesHandling.OmitNull)]
    public string? ModName { get; set; }

    [YamlMember(DefaultValuesHandling = DefaultValuesHandling.OmitEmptyCollections)]
    public Dictionary<string, EntityEntry> Entities { get; set; } = [];
    [YamlMember(DefaultValuesHandling = DefaultValuesHandling.OmitEmptyCollections)]
    public Dictionary<string, EntityEntry> Triggers { get; set; } = [];
    [YamlMember(DefaultValuesHandling = DefaultValuesHandling.OmitEmptyCollections)]
    public Dictionary<string, EffectEntry> Effects { get; set; } = [];

    private LanguageFile ApplyCopyAttributes()
    {
        // apply copy attributes
        ApplyCopy(Entities);
        ApplyCopy(Triggers);
        ApplyCopy(Effects);

        return this;

        static void ApplyCopy<T>(Dictionary<string, T> attributeListEntries) where T : AttributeListEntry
        {
            foreach (T effect in attributeListEntries.Values)
            {
                if (effect.Copy.Count == 0)
                    continue;

                Dictionary<string, NameDescriptionEntry> newAttributes = [];

                foreach (string copy in effect.Copy)
                {
                    if (!attributeListEntries.TryGetValue(copy, out T? copyFrom))
                        continue;

                    foreach (KeyValuePair<string, NameDescriptionEntry> attr in copyFrom.Attributes)
                        newAttributes[attr.Key] = attr.Value;
                }

                foreach (KeyValuePair<string, NameDescriptionEntry> attr in effect.Attributes)
                    newAttributes[attr.Key] = attr.Value;

                effect.Attributes = newAttributes;
                effect.Copy.Clear();
            }
        }
    }

    public static LanguageFile Deserialize(string yaml)
    {
        IDeserializer deserializer = new DeserializerBuilder()
                                     .WithNamingConvention(PascalCaseNamingConvention.Instance)
                                     .Build();
        return deserializer.Deserialize<LanguageFile>(yaml).ApplyCopyAttributes();
    }

    public static string Serialize(LanguageFile languageFile)
    {
        ISerializer serializer = new SerializerBuilder()
                                 .WithNamingConvention(PascalCaseNamingConvention.Instance)
                                 // multiline strings look kinda bleh without this but afaik you can't give them their own scalar style ?? even though that happens with ScalarStyle.Any
                                 // unless you il hook i guess but ummnbbb  please no
                                 // .WithDefaultScalarStyle(ScalarStyle.Literal)
                                 .Build();
        return serializer.Serialize(languageFile);
    }
}

public class AttributeListEntry
{
    [YamlMember(DefaultValuesHandling = DefaultValuesHandling.OmitEmptyCollections)]
    public HashSet<string> Copy { get; set; } = [];
    [YamlMember(DefaultValuesHandling = DefaultValuesHandling.OmitEmptyCollections)]
    public Dictionary<string, NameDescriptionEntry> Attributes { get; set; } = [];
}

public class EntityEntry : AttributeListEntry
{
    [YamlMember(DefaultValuesHandling = DefaultValuesHandling.OmitEmptyCollections)]
    public Dictionary<string, NameDescriptionEntry> Placements { get; set; } = [];
}

public class EffectEntry : AttributeListEntry
{
    [YamlMember(DefaultValuesHandling = DefaultValuesHandling.OmitNull)]
    public string? Name { get; set; }
}

public class NameDescriptionEntry
{
    [YamlMember(DefaultValuesHandling = DefaultValuesHandling.OmitNull)]
    public string? Name { get; set; }
    [YamlMember(DefaultValuesHandling = DefaultValuesHandling.OmitNull)]
    public string? Description { get; set; }
}
