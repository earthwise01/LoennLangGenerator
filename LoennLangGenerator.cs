using MonoMod.Cil;
using MonoMod.RuntimeDetour;
using System.Reflection;
using System.Reflection.Emit;
using System.Text;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace LoennLangGenerator;

#region Data Types

public class LanguageFile
{
    [YamlMember(DefaultValuesHandling = DefaultValuesHandling.OmitNull)]
    public string? ModID { get; set; }
    [YamlMember(DefaultValuesHandling = DefaultValuesHandling.OmitNull)]
    public string? ModName { get; set; }

    public Dictionary<string, EntityOrTrigger> Entities { get; set; } = [];
    public Dictionary<string, EntityOrTrigger> Triggers { get; set; } = [];
    public Dictionary<string, StylegroundEffect> Effects { get; set; } = [];
}

public class EntityOrTrigger {
    public Dictionary<string, EntityOrTriggerEntry> Placements { get; set; } = [];
    public HashSet<string> Copy { get; set; } = [];
    public Dictionary<string, EntityOrTriggerEntry> Attributes { get; set; } = [];

    public void Write(StreamWriter output, string type, string ID)
    {
        if (ID is null)
            return;

        output.WriteLine();
        output.WriteLine($"# {ID.ToExportedCommentTitle()}");

        if (Placements is { Count: > 0 })
        {
            foreach (var entry in Placements)
            {
                entry.Value.Write(output, ID, type, "placements", entry.Key);
            }
        }

        if (Attributes is { Count: > 0 })
        {
            foreach (var entry in Attributes)
            {
                entry.Value.Write(output, ID, type, "attributes", entry.Key);
            }
        }
    }
}

public class EntityOrTriggerEntry {
    [YamlMember(DefaultValuesHandling = DefaultValuesHandling.OmitNull)]
    public string? Name { get; set; }

    [YamlMember(DefaultValuesHandling = DefaultValuesHandling.OmitNull)]
    public string? Description { get; set; }

    public void Write(StreamWriter output, string objectID, string objectType, string entryType, string ID) {
        if (ID is null)
            return;

        if (Name is not null)
            output.WriteLine($"{objectType}.{objectID}.{entryType}.name.{ID}={Name}");
        if (Description is not null)
            output.WriteLine($"{objectType}.{objectID}.{entryType}.description.{ID}={Description.TrimEnd().Replace("\n", "\\n")}");
    }
}

public class StylegroundEffect {
    [YamlMember(DefaultValuesHandling = DefaultValuesHandling.OmitNull)]
    public string? Name { get; set; }
    public HashSet<string> Copy { get; set; } = [];
    public Dictionary<string, StylegroundEffectAttribute> Attributes { get; set; } = [];

    public void Write(StreamWriter output, string ID) {
        if (ID is null)
            return;

        output.WriteLine();
        output.WriteLine($"# {ID.ToExportedCommentTitle()}");

        if (Name is not null)
            output.WriteLine($"style.effects.{ID}.name={Name}");

        if (Attributes is { Count: > 0 }) {
            foreach (var attr in Attributes) {
                attr.Value.Write(output, ID, attr.Key);
            }
        }
    }
}

public class StylegroundEffectAttribute
{
    [YamlMember(DefaultValuesHandling = DefaultValuesHandling.OmitNull)]
    public string? Name { get; set; }

    [YamlMember(DefaultValuesHandling = DefaultValuesHandling.OmitNull)]
    public string? Description { get; set; }

    public void Write(StreamWriter output, string objectID, string ID)
    {
        if (ID is null)
            return;

        if (Name is not null)
            output.WriteLine($"style.effects.{objectID}.attribute.{ID}={Name}");
        if (Description is not null)
            output.WriteLine($"style.effects.{objectID}.description.{ID}={Description.TrimEnd().Replace("\n", "\\n")}");
    }
}

#endregion

public static class LoennLangGenerator
{
    private static string YamlPath = "en_gb.yaml";
    private static string LangPath = "en_gb.lang";

    public static void Main(string[] args)
    {
        bool decoding = false;

        if (args.Length == 1 && args[0] is "-h" or "--help")
        {
            Console.WriteLine($"usage: ./{Path.GetFileName(typeof(LoennLangGenerator).Assembly.Location)} [yaml path] [lang path] [-d]");
            Console.WriteLine("-d means the lang file should be converted into a yaml instead of the other way around");
            Console.WriteLine("only the file being converted from needs to exist, the other will always be overwritten");
            return;
        }

        if (args.Length >= 2)
        {
            YamlPath = args[0];
            LangPath = args[1];

            if (args.Length >= 3)
                decoding = args[2] == "-d";
        }

        if (decoding)
            Serialize(Decode());
        else
            Encode(Deserialize());
    }

    public static LanguageFile? Deserialize()
    {
        if (!File.Exists(YamlPath))
            return null;

        var deserializer = new DeserializerBuilder()
            .WithNamingConvention(PascalCaseNamingConvention.Instance)
            .Build();

        var yaml = File.ReadAllText(YamlPath);

        return deserializer.Deserialize<LanguageFile>(yaml);
    }

    public static void Encode(LanguageFile? lang)
    {
        if (lang is null)
        {
            Console.WriteLine($"couldn't find {YamlPath}!");
            return;
        }

        // apply copy attributes
        foreach (var entity in lang.Entities.Values)
        {
           var newAttributes = new Dictionary<string, EntityOrTriggerEntry>();

            foreach (var copy in entity.Copy)
            {
                if (!lang.Entities.TryGetValue(copy, out var copyFrom))
                    continue;

                foreach (var attr in copyFrom.Attributes)
                    newAttributes[attr.Key] = attr.Value;
            }

            foreach (var attr in entity.Attributes)
                newAttributes[attr.Key] = attr.Value;
            
            entity.Attributes = newAttributes;
        }

        foreach (var trigger in lang.Triggers.Values)
        {
           var newAttributes = new Dictionary<string, EntityOrTriggerEntry>();

            foreach (var copy in trigger.Copy)
            {
                if (!lang.Triggers.TryGetValue(copy, out var copyFrom))
                    continue;

                foreach (var attr in copyFrom.Attributes)
                    newAttributes[attr.Key] = attr.Value;
            }

            foreach (var attr in trigger.Attributes)
                newAttributes[attr.Key] = attr.Value;
            
            trigger.Attributes = newAttributes;
        }

        foreach (var effect in lang.Effects.Values)
        {
            var newAttributes = new Dictionary<string, StylegroundEffectAttribute>();

            foreach (var copy in effect.Copy)
            {
                if (!lang.Effects.TryGetValue(copy, out var copyFrom))
                    continue;

                foreach (var attr in copyFrom.Attributes)
                    newAttributes[attr.Key] = attr.Value;
            }

            foreach (var attr in effect.Attributes)
                newAttributes[attr.Key] = attr.Value;
            
            effect.Attributes = newAttributes;
        }

        using var output = File.CreateText(LangPath);

        output.WriteLine($"# Lönn language file for {lang.ModName ?? "???"}, generated from {Path.GetFileName(YamlPath)} using LönnLangGenerator.");
        output.WriteLine();

        // mod id/name
        if (lang.ModID is not null && lang.ModName is not null)
        {
            output.WriteLine("# -- Mod Name --");
            output.WriteLine($"mods.{lang.ModID}.name={lang.ModName}");
            output.WriteLine();
        }

        // entities
        if (lang.Entities is { Count: > 0 })
        {
            output.WriteLine("# -- Entities --");

            foreach (var entity in lang.Entities)
            {
                if (!entity.Key.StartsWith('$')) // entries starting with '$' should only be used with the Copy attribute
                    entity.Value.Write(output, "entities", entity.Key);
            }

            output.WriteLine();
        }

        if (lang.Triggers is { Count: > 0 })
        {
            output.WriteLine("# -- Triggers --");

            foreach (var entity in lang.Triggers)
            {
                if (!entity.Key.StartsWith('$')) // entries starting with '$' should only be used with the Copy attribute
                    entity.Value.Write(output, "triggers", entity.Key);
            }

            output.WriteLine();
        }

        if (lang.Effects is { Count: > 0 })
        {
            output.WriteLine("# -- Styleground Effects --");

            foreach (var effect in lang.Effects)
            {
                if (!effect.Key.StartsWith('$')) // entries starting with '$' should only be used with the Copy attribute
                    effect.Value.Write(output, effect.Key);
            }

            output.WriteLine();
        }

        output.Flush();

        Console.WriteLine($"converted {YamlPath} into {LangPath}");
    }

    public static LanguageFile? Decode()
    {
        if (!File.Exists(LangPath))
            return null;

        var file = File.ReadLines(LangPath);
        var lang = new LanguageFile();

        foreach (var line in file)
        {
            if (string.IsNullOrWhiteSpace(line) || line.StartsWith('#'))
                continue;

            var parts = line.Split('=', 2);
            var key = parts[0].Split('.');
            var translated = parts[1].Replace("\\n", "\n");

            // mod name
            if (key[0] is "mods")
            {
                lang.ModID = key[1];
                lang.ModName = translated;
                continue;
            }

            // entities / triggers
            if (key[0] is "entities" or "triggers")
            {
                var isTrigger = key[0] is "triggers";
                var entities = isTrigger ? lang.Triggers : lang.Entities;

                var entityId = key[1];
                if (!entities.TryGetValue(entityId, out var entity))
                {
                    entity = new EntityOrTrigger();
                    entities[entityId] = entity;
                }

                var isPlacement = key[2] is "placements";
                var entries = isPlacement ? entity.Placements : entity.Attributes;

                var entryName = key[4];
                if (!entries.TryGetValue(entryName, out var entry))
                {
                    entry = new EntityOrTriggerEntry();
                    entries[entryName] = entry;
                }

                if (key[3] is "description")
                    entry.Description = translated;
                else if (key[3] is "name")
                    entry.Name = translated;

                continue;
            }

            if (key[0] is "style" && key[1] is "effects")
            {
                var effectId = key[2];
                if (!lang.Effects.TryGetValue(effectId, out var effect))
                {
                    effect = new StylegroundEffect();
                    lang.Effects[effectId] = effect;
                }

                if (key[3] is "name")
                {
                    effect.Name = translated;
                    continue;
                }

                var attrName = key[4];
                if (!effect.Attributes.TryGetValue(attrName, out var attr))
                {
                    attr = new StylegroundEffectAttribute();
                    effect.Attributes[attrName] = attr;
                }

                if (key[3] is "description")
                    attr.Description = translated;
                else if (key[3] is "attribute")
                    attr.Name = translated;
            }
        }

        return lang;
    }

    public static void Serialize(LanguageFile? lang)
    {
#if DEBUG
        // :3
        // (yamldotnet doesnt let you specifiy different multiline and single line scalar styles unless the style is "any", but then you cant change what it picks between)
        // (i am too celeste modding brained to think of a better solution so   go my il hook)
        using var ilHook = new ILHook(typeof(Emitter).GetMethod("SelectScalarStyle", BindingFlags.Instance | BindingFlags.NonPublic)!, IL_SelectScalarStyle);
#endif

        var serializer = new SerializerBuilder()
            .WithNamingConvention(PascalCaseNamingConvention.Instance)
            .Build();
        var yaml = serializer.Serialize(lang);

        using var output = File.CreateText(YamlPath);
        output.WriteLine(yaml);
        output.Flush();

        Console.WriteLine($"converted {LangPath} into {YamlPath}");
    }

#if DEBUG
    private static void IL_SelectScalarStyle(ILContext il)
    {
        var cursor = new ILCursor(il);

        cursor.GotoNext(i => i.OpCode == Mono.Cecil.Cil.OpCodes.Ldc_I4_5).Next!.OpCode = Mono.Cecil.Cil.OpCodes.Ldc_I4_4;
    }
#endif

    public static string ToExportedCommentTitle(this string id)
    {
        var split = id.Split('/', 2);
        id = split.Length == 2 ? split[1] : id;

        var strBuilder = new StringBuilder();

        for (int i = 0; i < id.Length; i++)
        {
            var c = id[i];

            if (i > 0 && char.IsUpper(c) && (char.IsLower(id[i - 1]) || (i < id.Length - 1 && char.IsLower(id[i + 1]))))
                strBuilder.Append(' ');

            strBuilder.Append(c);
        }

        return strBuilder.ToString();
    }

}
