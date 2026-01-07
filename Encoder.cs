using System.Text;

namespace LoennLangGenerator;

public static class Encoder
{
    public static string Encode(LanguageFile lang)
    {
        StringBuilder langFileBuilder = new StringBuilder();

        langFileBuilder.AppendLine($"# Lönn language file for {lang.ModName ?? "???"}, generated using LönnLangGenerator.");
        langFileBuilder.AppendLine();

        // mod id/name
        if (lang.ModID is not null && lang.ModName is not null)
        {
            langFileBuilder.AppendLine("# -- Mod Name --");
            langFileBuilder.AppendLine($"mods.{lang.ModID}.name={lang.ModName}");
            langFileBuilder.AppendLine();
        }

        // entities
        if (lang.Entities is { Count: > 0 })
        {
            langFileBuilder.AppendLine("# -- Entities --");

            foreach ((string entityId, EntityEntry entity) in lang.Entities)
            {
                if (!entityId.StartsWith('$')) // entries starting with '$' should only be used with the Copy attribute
                    WriteEntity(langFileBuilder, entity, entityId, isTrigger: false);
            }

            langFileBuilder.AppendLine();
        }

        if (lang.Triggers is { Count: > 0 })
        {
            langFileBuilder.AppendLine("# -- Triggers --");

            foreach ((string entityId, EntityEntry trigger) in lang.Triggers)
            {
                if (!entityId.StartsWith('$')) // entries starting with '$' should only be used with the Copy attribute
                    WriteEntity(langFileBuilder, trigger, entityId, isTrigger: true);
            }

            langFileBuilder.AppendLine();
        }

        if (lang.Effects is { Count: > 0 })
        {
            langFileBuilder.AppendLine("# -- Styleground Effects --");

            foreach ((string entityId, EffectEntry effect) in lang.Effects)
            {
                if (!entityId.StartsWith('$')) // entries starting with '$' should only be used with the Copy attribute
                    WriteEffect(langFileBuilder, effect, entityId);
            }

            langFileBuilder.AppendLine();
        }

        return langFileBuilder.ToString();
    }

    private static void WriteEntity(StringBuilder writeTo, EntityEntry entity, string entityId, bool isTrigger)
    {
        writeTo.AppendLine();
        writeTo.AppendLine($"# {entityId.ToExportedCommentTitle()}");

        string prefix = isTrigger ? $"triggers.{entityId}" : $"entities.{entityId}";
        if (entity.Placements is { Count: > 0 })
        {
            foreach ((string entryId, NameDescriptionEntry entry) in entity.Placements)
                WriteNameDescriptionPair(writeTo, entry, entryId, $"{prefix}.placements");
        }

        if (entity.Attributes is { Count: > 0 })
        {
            foreach ((string entryId, NameDescriptionEntry entry) in entity.Attributes)
                WriteNameDescriptionPair(writeTo, entry, entryId, $"{prefix}.attributes");
        }

        return;

        static void WriteNameDescriptionPair(StringBuilder writeTo, NameDescriptionEntry entry, string entryId, string prefix)
        {
            if (entry.Name is not null)
                writeTo.AppendLine($"{prefix}.name.{entryId}={entry.Name}");
            if (entry.Description is not null)
                writeTo.AppendLine($"{prefix}.description.{entryId}={entry.Description.TrimEnd().Replace("\n", "\\n")}");
        }
    }

    private static void WriteEffect(StringBuilder writeTo, EffectEntry effect, string effectId)
    {
        writeTo.AppendLine();
        writeTo.AppendLine($"# {effectId.ToExportedCommentTitle()}");

        string prefix = $"style.effects.{effectId}";
        if (effect.Name is not null)
            writeTo.AppendLine($"{prefix}.name={effect.Name}");

        if (effect.Attributes is { Count: > 0 })
        {
            foreach ((string entryId, NameDescriptionEntry entry) in effect.Attributes)
                WriteNameDescriptionPair(writeTo, entry, entryId, prefix);
        }

        return;

        static void WriteNameDescriptionPair(StringBuilder writeTo, NameDescriptionEntry entry, string entryId, string prefix)
        {
            if (entry.Name is not null)
                writeTo.AppendLine($"{prefix}.attribute.{entryId}={entry.Name}");
            if (entry.Description is not null)
                writeTo.AppendLine($"{prefix}.description.{entryId}={entry.Description.TrimEnd().Replace("\n", "\\n")}");
        }
    }

    private static string ToExportedCommentTitle(this string id)
    {
        string[] split = id.Split('/', 2);
        id = split.Length == 2 ? split[1] : id;

        StringBuilder strBuilder = new StringBuilder();

        for (int i = 0; i < id.Length; i++)
        {
            char c = id[i];

            if (i > 0 && char.IsUpper(c) && (char.IsLower(id[i - 1]) || (i < id.Length - 1 && char.IsLower(id[i + 1]))))
                strBuilder.Append(' ');

            strBuilder.Append(c);
        }

        return strBuilder.ToString();
    }
}
