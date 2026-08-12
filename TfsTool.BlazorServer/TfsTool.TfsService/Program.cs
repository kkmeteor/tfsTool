using System;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.ServiceProcess;
using System.Web.Http;
using Microsoft.Owin.Hosting;
using Owin;
using TfsTool.TfsService.Services;

namespace TfsTool.TfsService
{
    /// <summary>
    /// 程序入口，支持控制台模式和 Windows Service 模式
    /// </summary>
    class Program
    {
        static void Main(string[] args)
        {
            // Credential setup mode: TfsTool.TfsService.exe --set-credential <username> <password>
            if (args.Length >= 3 && args[0] == "--set-credential")
            {
                RunSetCredential(args[1], args[2]);
                return;
            }

            // Credential check mode: TfsTool.TfsService.exe --check-credential
            if (args.Length >= 1 && args[0] == "--check-credential")
            {
                RunCheckCredential();
                return;
            }

            if (Environment.UserInteractive)
            {
                // 控制台模式（开发调试用）
                RunConsole();
            }
            else
            {
                // Windows Service 模式
                ServiceBase.Run(new ServiceBase[] { new TfsWindowsService() });
            }
        }

        /// <summary>
        /// 设置 TFS 凭证（DPAPI 加密存储到 credentials.json）
        /// </summary>
        private static void RunSetCredential(string username, string password)
        {
            try
            {
                CredentialManager.SaveCredentials(username, password);
                Console.WriteLine("[OK] TFS credentials encrypted and saved to credentials.json");
                Console.WriteLine($"  Username: {username}");
                Console.WriteLine($"  Password: ****");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ERROR] Failed to save credentials: {ex.Message}");
                Environment.ExitCode = 1;
            }
        }

        /// <summary>
        /// 检查凭证是否已配置
        /// </summary>
        private static void RunCheckCredential()
        {
            if (CredentialManager.IsConfigured())
            {
                Console.WriteLine("[OK] TFS credentials are configured.");
            }
            else
            {
                Console.WriteLine("[WARN] TFS credentials are NOT configured.");
                Environment.ExitCode = 1;
            }
        }

        /// <summary>
        /// 控制台模式运行
        /// </summary>
        private static void RunConsole()
        {
            string localIp = GetLocalIpAddress();
            int port = 9001;
            string baseAddress = $"http://+:{port}/";

            Console.WriteLine("==============================================");
            Console.WriteLine("TFS Service (内部 TFS 操作服务)");
            Console.WriteLine("==============================================");
            Console.WriteLine();

            // 检查并配置 URL 预留
            if (!IsUrlReserved(port))
            {
                Console.WriteLine("配置 URL 预留...");
                if (!TryReserveUrl(port))
                {
                    Console.WriteLine("URL 预留失败，请以管理员身份运行");
                    Console.ReadKey();
                    return;
                }
            }

            try
            {
                using (WebApp.Start<Startup>(url: baseAddress))
                {
                    FileLogger.Info($"TFS 服务已启动，监听端口 {port}");
                    Console.WriteLine($"服务已启动！");
                    Console.WriteLine($"  http://localhost:{port}/");
                    Console.WriteLine($"  http://{localIp}:{port}/");
                    Console.WriteLine();
                    Console.WriteLine("按 Enter 退出...");
                    Console.ReadLine();
                }
            }
            catch (Exception ex)
            {
                FileLogger.Error("启动失败", ex);
                Console.WriteLine($"启动失败: {ex.Message}");
                Console.ReadKey();
            }
        }

        private static bool IsUrlReserved(int port)
        {
            try
            {
                var process = Process.Start(new ProcessStartInfo
                {
                    FileName = "netsh",
                    Arguments = $"http show urlacl url=http://+:{port}/",
                    RedirectStandardOutput = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                });
                string output = process.StandardOutput.ReadToEnd();
                process.WaitForExit();
                return output.Contains($"http://+:{port}/");
            }
            catch { return false; }
        }

        private static bool TryReserveUrl(int port)
        {
            try
            {
                var process = Process.Start(new ProcessStartInfo
                {
                    FileName = "netsh",
                    Arguments = $"http add urlacl url=http://+:{port}/ user=\"Everyone\"",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                });
                process.WaitForExit();
                return process.ExitCode == 0;
            }
            catch { return false; }
        }

        private static string GetLocalIpAddress()
        {
            try
            {
                var hostName = Dns.GetHostName();
                var ip = Dns.GetHostAddresses(hostName)
                    .FirstOrDefault(ip => ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork && !IPAddress.IsLoopback(ip));
                return ip?.ToString() ?? "127.0.0.1";
            }
            catch { return "127.0.0.1"; }
        }
    }

    /// <summary>
    /// Windows Service 包装
    /// </summary>
    public class TfsWindowsService : ServiceBase
    {
        private IDisposable _webApp;

        public TfsWindowsService()
        {
            ServiceName = "TfsTool.TfsService";
        }

        protected override void OnStart(string[] args)
        {
            int port = 9001;
            string baseAddress = $"http://+:{port}/";
            _webApp = WebApp.Start<Startup>(url: baseAddress);
            FileLogger.Info($"Windows Service 已启动，监听端口 {port}");
        }

        protected override void OnStop()
        {
            _webApp?.Dispose();
            FileLogger.Info("Windows Service 已停止");
        }
    }

    /// <summary>
    /// OWIN Startup 配置
    /// </summary>
    public class Startup
    {
        public void Configuration(IAppBuilder app)
        {
            // 允许所有来源的 CORS
            app.UseCors(Microsoft.Owin.Cors.CorsOptions.AllowAll);

            // HTTP 请求日志中间件
            app.Use(async (context, next) =>
            {
                var stopwatch = Stopwatch.StartNew();
                FileLogger.Info($"--> {context.Request.Method} {context.Request.Uri}");

                await next();

                stopwatch.Stop();
                FileLogger.Info($"<-- {context.Request.Method} {context.Request.Uri} - {context.Response.StatusCode} ({stopwatch.ElapsedMilliseconds}ms)");
            });

            // Web API 配置
            var config = new HttpConfiguration();
            config.MapHttpAttributeRoutes();
            config.Routes.MapHttpRoute(
                name: "DefaultApi",
                routeTemplate: "api/{controller}/{action}/{id}",
                defaults: new { id = RouteParameter.Optional }
            );

            app.UseWebApi(config);
        }
    }
}
