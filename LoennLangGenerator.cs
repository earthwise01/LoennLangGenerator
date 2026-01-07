namespace LoennLangGenerator;

public static class LoennLangGenerator
{
    public static int Main(string[] args)
    {
        // todo: make this not Suck (probably add a proper cli or something)

        if (args.Length < 1 || args[0] is "-h" or "--help")
        {
            Console.WriteLine($"usage: ./{Path.GetFileName(typeof(LoennLangGenerator).Assembly.Location)} [yaml/lang path]");
            Console.WriteLine("if a .yaml is given, it will be converted into a .lang, and vice versa");
            Console.WriteLine("only the file being converted from needs to exist, the other will always be overwritten");
            return 0;
        }

        string inputFile = args[0];
        if (inputFile.EndsWith(".yaml"))
        {
            string outputFile = inputFile.Replace(".yaml", ".lang");
            YamlToLang(inputFile, outputFile);
            Console.WriteLine($"Converted {inputFile} into {outputFile}!");
            return 0;
        }

        if (inputFile.EndsWith(".lang"))
        {
            string outputFile = inputFile.Replace(".lang", ".yaml");
            LangToYaml(inputFile, outputFile);
            Console.WriteLine($"Converted {inputFile} into {outputFile}!");
            return 0;
        }

        Console.WriteLine($"{inputFile} is neither a LönnLangGenerator .yaml file or a Lönn .lang file!");
        return 1;
    }

    private static void YamlToLang(string yamlPath, string langPath)
    {
        if (!File.Exists(yamlPath))
            throw new Exception($"Could not find language file yaml at {yamlPath}!");

        File.WriteAllText(langPath, Encoder.Encode(LanguageFile.Deserialize(File.ReadAllText(yamlPath))));
    }

    private static void LangToYaml(string langPath, string yamlPath)
    {
        if (!File.Exists(langPath))
            throw new Exception($"Could not find Lönn language file at {langPath}!");

        File.WriteAllText(yamlPath, LanguageFile.Serialize(Decoder.Decode(File.ReadLines(langPath))));
    }
}
