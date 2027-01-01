using System.Net;
using System.Net.Sockets;
using System.Text;
using SptmBackend.Controllers;
using SptmBackend.Services;

namespace SptmBackend;

/// <summary>
/// Pure Native C# HTTP/1.1 Server built on System.Net.Sockets.TcpListener (zero admin URLACL needed).
/// Serves both REST API endpoints (/api/*) and static Frontend assets (HTML5, CSS3, JS, Bootstrap 5).
/// </summary>
public static class Program
{
    public static async Task Main(string[] args)
    {
        int port = 5080;
        if (args.Length > 0 && int.TryParse(args[0], out int customPort))
        {
            port = customPort;
        }

        string baseDir = AppContext.BaseDirectory;
        string projectRoot = Path.GetFullPath(Path.Combine(baseDir, "..", "..", "..", ".."));
        if (!Directory.Exists(Path.Combine(projectRoot, "Frontend")))
        {
            projectRoot = Directory.GetCurrentDirectory();
            if (Path.GetFileName(projectRoot).Equals("Backend", StringComparison.OrdinalIgnoreCase))
            {
                projectRoot = Path.GetFullPath(Path.Combine(projectRoot, ".."));
            }
        }

        string dataDir = Path.Combine(projectRoot, "Backend", "Data");
        string frontendDir = Path.Combine(projectRoot, "Frontend");

        var store = new DataStore(dataDir);
        var notificationService = new NotificationService();
        var router = new ApiRouter(store, notificationService);

        if (args.Contains("--self-test"))
        {
            RunInProcessSelfTest(router);
            return;
        }

        var listener = new TcpListener(IPAddress.Loopback, port);
        listener.Start();

        Console.WriteLine("=================================================================");
        Console.WriteLine(" SMART PROJECT & TASK MANAGEMENT SYSTEM (SPTM) - NATIVE C# SERVER");
        Console.WriteLine($" Listening on: http://localhost:{port}/");
        Console.WriteLine($" Frontend Root: {frontendDir}");
        Console.WriteLine($" Database JSON: {Path.Combine(dataDir, "sptm_db.json")}");
        Console.WriteLine("=================================================================");

        while (true)
        {
            var client = await listener.AcceptTcpClientAsync();
            _ = Task.Run(() => HandleClientAsync(client, router, frontendDir));
        }
    }

    private static async Task HandleClientAsync(TcpClient client, ApiRouter router, string frontendDir)
    {
        try
        {
            using (client)
            await using (var stream = client.GetStream())
            {
                var req = await ParseHttpRequestAsync(stream);
                if (req == null) return;

                SimpleHttpResponse res;
                if (req.Path.Equals("/favicon.ico", StringComparison.OrdinalIgnoreCase))
                {
                    res = new SimpleHttpResponse { StatusCode = 204, ContentType = "image/x-icon", BodyBytes = Array.Empty<byte>() };
                }
                else
                {
                    res = req.Path.StartsWith("/api", StringComparison.OrdinalIgnoreCase)
                        ? router.HandleApi(req)
                        : ServeStaticFile(frontendDir, req.Path);
                }

                await WriteHttpResponseAsync(stream, res);
            }
        }
        catch (IOException)
        {
            // Client disconnected cleanly
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[SPTM Server Error] {ex.Message}");
        }
    }

    private static async Task<SimpleHttpRequest?> ParseHttpRequestAsync(NetworkStream stream)
    {
        byte[] buf = new byte[65536];
        int totalRead = 0;
        int headerEnd = -1;

        while (headerEnd < 0 && totalRead < buf.Length)
        {
            int n = await stream.ReadAsync(buf.AsMemory(totalRead, buf.Length - totalRead));
            if (n <= 0) break;
            totalRead += n;
            headerEnd = FindHeaderEnd(buf, totalRead);
        }

        if (headerEnd < 0) return null;

        string headerText = Encoding.UTF8.GetString(buf, 0, headerEnd);
        string[] lines = headerText.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        if (lines.Length == 0) return null;

        string[] requestLine = lines[0].Split(' ');
        if (requestLine.Length < 2) return null;

        string method = requestLine[0];
        string rawTarget = requestLine[1];

        int contentLength = 0;
        foreach (string line in lines.Skip(1))
        {
            int colon = line.IndexOf(':');
            if (colon > 0 && line[..colon].Trim().Equals("Content-Length", StringComparison.OrdinalIgnoreCase))
            {
                int.TryParse(line[(colon + 1)..].Trim(), out contentLength);
            }
        }

        int bodyStart = headerEnd + 4;
        int bodyAlreadyRead = Math.Max(0, totalRead - bodyStart);
        byte[] bodyBytes = new byte[contentLength];
        if (contentLength > 0)
        {
            int toCopy = Math.Min(bodyAlreadyRead, contentLength);
            Array.Copy(buf, bodyStart, bodyBytes, 0, toCopy);
            int remaining = contentLength - toCopy;
            int offset = toCopy;
            while (remaining > 0)
            {
                int n = await stream.ReadAsync(bodyBytes.AsMemory(offset, remaining));
                if (n <= 0) break;
                offset += n;
                remaining -= n;
            }
        }

        string path = rawTarget;
        var queryDict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        int qIdx = rawTarget.IndexOf('?');
        if (qIdx >= 0)
        {
            path = rawTarget[..qIdx];
            string queryPart = rawTarget[(qIdx + 1)..];
            foreach (string pair in queryPart.Split('&', StringSplitOptions.RemoveEmptyEntries))
            {
                string[] kv = pair.Split('=', 2);
                string key = Uri.UnescapeDataString(kv[0]);
                string val = kv.Length > 1 ? Uri.UnescapeDataString(kv[1]) : "";
                queryDict[key] = val;
            }
        }

        return new SimpleHttpRequest
        {
            Method = method,
            Path = Uri.UnescapeDataString(path),
            Query = queryDict,
            Body = contentLength > 0 ? Encoding.UTF8.GetString(bodyBytes) : string.Empty
        };
    }

    private static int FindHeaderEnd(byte[] buf, int len)
    {
        for (int i = 0; i <= len - 4; i++)
        {
            if (buf[i] == '\r' && buf[i + 1] == '\n' && buf[i + 2] == '\r' && buf[i + 3] == '\n')
                return i;
        }
        return -1;
    }

    private static SimpleHttpResponse ServeStaticFile(string frontendDir, string urlPath)
    {
        string relativePath = urlPath == "/" ? "index.html" : urlPath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
        string fullPath = Path.GetFullPath(Path.Combine(frontendDir, relativePath));

        if (!fullPath.StartsWith(Path.GetFullPath(frontendDir), StringComparison.OrdinalIgnoreCase) || !File.Exists(fullPath))
        {
            return new SimpleHttpResponse
            {
                StatusCode = 404,
                ContentType = "text/plain; charset=utf-8",
                BodyBytes = Encoding.UTF8.GetBytes("404 Not Found")
            };
        }

        string ext = Path.GetExtension(fullPath).ToLowerInvariant();
        string contentType = ext switch
        {
            ".html" => "text/html; charset=utf-8",
            ".css" => "text/css; charset=utf-8",
            ".js" => "application/javascript; charset=utf-8",
            ".json" => "application/json; charset=utf-8",
            ".svg" => "image/svg+xml",
            ".png" => "image/png",
            _ => "application/octet-stream"
        };

        return new SimpleHttpResponse
        {
            StatusCode = 200,
            ContentType = contentType,
            BodyBytes = File.ReadAllBytes(fullPath)
        };
    }

    private static async Task WriteHttpResponseAsync(NetworkStream stream, SimpleHttpResponse res)
    {
        string reason = res.StatusCode switch
        {
            200 => "OK",
            201 => "Created",
            204 => "No Content",
            400 => "Bad Request",
            401 => "Unauthorized",
            404 => "Not Found",
            409 => "Conflict",
            _ => "Internal Server Error"
        };

        string headers =
            $"HTTP/1.1 {res.StatusCode} {reason}\r\n" +
            $"Content-Type: {res.ContentType}\r\n" +
            $"Content-Length: {res.BodyBytes.Length}\r\n" +
            "Access-Control-Allow-Origin: *\r\n" +
            "Access-Control-Allow-Methods: GET, POST, PATCH, OPTIONS\r\n" +
            "Access-Control-Allow-Headers: Content-Type\r\n" +
            "Connection: close\r\n\r\n";

        byte[] headerBytes = Encoding.ASCII.GetBytes(headers);
        await stream.WriteAsync(headerBytes);
        if (res.BodyBytes.Length > 0)
        {
            await stream.WriteAsync(res.BodyBytes);
        }
        await stream.FlushAsync();
    }

    private static void RunInProcessSelfTest(ApiRouter router)
    {
        Console.WriteLine("Running Native C# In-Process API Verification...");
        var r1 = router.HandleApi(new SimpleHttpRequest { Method = "POST", Path = "/api/auth/login", Body = "{\"email\":\"pm@sptm.de\",\"password\":\"sptm123\"}" });
        Console.WriteLine($"[1] POST /api/auth/login -> HTTP {r1.StatusCode}");

        var r2 = router.HandleApi(new SimpleHttpRequest { Method = "POST", Path = "/api/tasks/assign", Body = "{\"projId\":1,\"title\":\"Blocked Task\",\"assignedEmpId\":104,\"priority\":\"High\",\"actorId\":101}" });
        Console.WriteLine($"[2] POST /api/tasks/assign (Over-allocated dev=104) -> HTTP {r2.StatusCode} (Expected 409)");

        var r3 = router.HandleApi(new SimpleHttpRequest { Method = "POST", Path = "/api/tasks/assign", Body = "{\"projId\":1,\"title\":\"JWT Auth Filter\",\"assignedEmpId\":102,\"priority\":\"High\",\"actorId\":101}" });
        Console.WriteLine($"[3] POST /api/tasks/assign (Available dev=102) -> HTTP {r3.StatusCode} (Expected 201)");

        var r4 = router.HandleApi(new SimpleHttpRequest { Method = "PATCH", Path = "/api/tasks/1006/status", Body = "{\"newStatus\":\"Ready for QA\",\"actorId\":103}" });
        Console.WriteLine($"[4] PATCH /api/tasks/1006/status -> HTTP {r4.StatusCode} (Expected 200 + AuditLog + QA Notify)");

        var r5 = router.HandleApi(new SimpleHttpRequest { Method = "POST", Path = "/api/qa/validate", Body = "{\"taskId\":1003,\"buildPassed\":true,\"actorId\":105}" });
        Console.WriteLine($"[5] POST /api/qa/validate (Pass) -> HTTP {r5.StatusCode} (Expected 200)");

        var r6 = router.HandleApi(new SimpleHttpRequest { Method = "GET", Path = "/api/reports/productivity" });
        var r7 = router.HandleApi(new SimpleHttpRequest { Method = "GET", Path = "/api/reports/productivity" });
        Console.WriteLine($"[6] GET /api/reports/productivity x2 -> HTTP {r6.StatusCode} / {r7.StatusCode}");

        if (r1.StatusCode != 200 || r2.StatusCode != 409 || r3.StatusCode != 201 || r4.StatusCode != 200 || r5.StatusCode != 200 || r6.StatusCode != 200)
        {
            Environment.ExitCode = 1;
            throw new InvalidOperationException("One or more self-test assertions failed!");
        }
        Console.WriteLine("ALL NATIVE C# API SELF-TESTS PASSED 100%!");
    }
}
