using Godot;
using Engine = twodog.Engine;

internal static class Program
{
    private static async Task<int> Main(string[] args)
    {
        Console.WriteLine("Immune Vector (web) starting...");

        // Register source-generated Godot plugins initializer for WebAssembly.
        Engine.RegisterWebPluginsInitializer(TwoDogWebBoot.PluginsInitializer());

        var engine = new Engine("ImmuneVector", args: args);
        try
        {
            engine.Start();
            GD.Print("Immune Vector 2dog WebAssembly running!");
            engine.Run();
        }
        catch
        {
            await engine.DisposeAsync();
            throw;
        }

        return 0;
    }
}
