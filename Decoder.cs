namespace LoennLangGenerator;

public static class Decoder
{
    public static LanguageFile Decode(IEnumerable<string> lines)
    {
        LanguageFile lang = new LanguageFile();

        foreach (string line in lines)
        {
            if (string.IsNullOrWhiteSpace(line) || line.StartsWith('#'))
                continue;

            string[] parts = line.Split('=', 2);
            string[] languageKey = parts[0].Split('.');
            string translated = parts[1]; // .Replace("\\n", "\n");

            switch (languageKey[0])
            {
                // mod name
                case "mods":
                {
                    lang.ModID = languageKey[1];
                    lang.ModName = translated;
                    continue;
                }
                // entities / triggers
                case "entities" or "triggers":
                {
                    bool isTrigger = languageKey[0] == "triggers";
                    Dictionary<string, EntityEntry> entities = isTrigger ? lang.Triggers : lang.Entities;

                    string entityId = languageKey[1];
                    if (!entities.TryGetValue(entityId, out EntityEntry? entity))
                    {
                        entity = new EntityEntry();
                        entities[entityId] = entity;
                    }

                    bool isPlacement = languageKey[2] == "placements";
                    Dictionary<string, NameDescriptionEntry> entries = isPlacement ? entity.Placements : entity.Attributes;

                    string entryId = languageKey[4];
                    if (!entries.TryGetValue(entryId, out NameDescriptionEntry? entry))
                    {
                        entry = new NameDescriptionEntry();
                        entries[entryId] = entry;
                    }

                    if (languageKey[3] is "description")
                        entry.Description = translated;
                    if (languageKey[3] is "name")
                        entry.Name = translated;

                    continue;
                }
                // styleground effects
                case "style" when languageKey[1] == "effects":
                {
                    string effectId = languageKey[2];
                    if (!lang.Effects.TryGetValue(effectId, out EffectEntry? effect))
                    {
                        effect = new EffectEntry();
                        lang.Effects[effectId] = effect;
                    }

                    if (languageKey[3] == "name")
                    {
                        effect.Name = translated;
                        continue;
                    }

                    string attrId = languageKey[4];
                    if (!effect.Attributes.TryGetValue(attrId, out NameDescriptionEntry? attr))
                    {
                        attr = new NameDescriptionEntry();
                        effect.Attributes[attrId] = attr;
                    }

                    if (languageKey[3] == "description")
                        attr.Description = translated;
                    if (languageKey[3] == "attribute")
                        attr.Name = translated;

                    continue;
                }
            }
        }

        return lang;
    }
}
