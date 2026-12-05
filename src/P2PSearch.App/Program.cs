using P2PSearch.App.Cli;
using P2PSearch.App.Web;

namespace P2PSearch.App;

public static class Program
{
    public static async Task<int> Main(string[] args)
    {
        if (args.Length > 0 && args[0].Equals("cli", StringComparison.OrdinalIgnoreCase))
        {
            return await CliModeRunner.RunSearchCommandAsync(args[1..]).ConfigureAwait(false);
        }

        if (args.Length > 0 && args[0].Equals("benchmark", StringComparison.OrdinalIgnoreCase))
        {
            return await CliModeRunner.RunBenchmarkCommandAsync(args[1..]).ConfigureAwait(false);
        }

        await WebServerHost.RunAsync(args).ConfigureAwait(false);
        return 0;
    }
}
