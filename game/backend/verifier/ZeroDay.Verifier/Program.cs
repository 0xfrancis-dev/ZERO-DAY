using System;
using System.IO;
using System.Text;
using ZeroDay.Engine.Server;

// Usage:  echo '{"action":"career"}' | dotnet ZeroDay.Verifier.dll
// Exit code 0 always when a JSON answer was produced (check "ok" in it); 2 only if stdin is empty.
public static class Program
{
    private const int MaxRequestBytes = 2 * 1024 * 1024;

    public static int Main()
    {
        string request;
        using (var stdin = Console.OpenStandardInput())
        using (var ms = new MemoryStream())
        {
            var buffer = new byte[8192]; int n;
            while ((n = stdin.Read(buffer, 0, buffer.Length)) > 0)
            {
                ms.Write(buffer, 0, n);
                if (ms.Length > MaxRequestBytes) { Console.Out.Write("{\"ok\":false,\"error\":\"Request too large.\"}"); return 0; }
            }
            request = Encoding.UTF8.GetString(ms.ToArray());
        }
        if (string.IsNullOrWhiteSpace(request)) { Console.Error.WriteLine("empty request"); return 2; }
        Console.Out.Write(ServerAuthority.Handle(request));
        return 0;
    }
}
