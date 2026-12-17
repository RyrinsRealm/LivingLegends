namespace LivingLegends.Integration;

// From the LivingLegends repo root:
//   dotnet run --project integration\tool -- validate <mod folder>
//   dotnet run --project integration\tool -- brief <mod folder>
// Exit codes: 0 pass, 1 the mod failed a check, 2 a wrong command line.
public static class Program
{
    const string Usage = "usage: dotnet run --project integration\\tool -- validate|brief <mod folder>";

    public static int Main(string[] args) => Run(args, Console.Out);

    public static int Run(string[] args, TextWriter output)
    {
        if (args.Length != 2 || args[0] is not ("validate" or "brief"))
        {
            output.WriteLine(Usage);
            return 2;
        }
        var folder = Path.GetFullPath(args[1]);
        if (!Directory.Exists(folder))
        {
            output.WriteLine($"no folder at {folder}");
            output.WriteLine(Usage);
            return 2;
        }

        var (failures, manifest) = Validator.Check(folder);
        if (manifest is null)
        {
            foreach (var failure in failures) output.WriteLine(failure);
            return 1;
        }
        if (args[0] == "validate")
        {
            output.WriteLine($"pass: {manifest.ModuleId}");
            return 0;
        }
        output.Write(Brief.Write(manifest));
        return 0;
    }
}
