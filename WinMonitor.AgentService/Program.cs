using System;
using System.Linq;
using System.Net;
using System.ServiceProcess;
using System.Threading;
using WinMonitor.AgentService.Services;

namespace WinMonitor.AgentService
{
    static class Program
    {
        static void Main(string[] args)
        {
            if (args.Any(a => a.Equals("--console", StringComparison.OrdinalIgnoreCase)))
            {
                RunAsConsole();
                return;
            }

            var servicesToRun = new ServiceBase[]
            {
                new AgentWindowsService()
            };
            ServiceBase.Run(servicesToRun);
        }

        /// <summary>
        /// 콘솔 모드: 디버깅/테스트용. ServiceBase 없이 직접 Worker 실행.
        /// </summary>
        static void RunAsConsole()
        {
            Console.WriteLine("[WinMonitor AgentService] 콘솔 모드 시작...");

            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;

            // 자체서명 인증서 허용 (테스트용)
            ServicePointManager.ServerCertificateValidationCallback =
                (sender, cert, chain, errors) => true;

            var config = ConfigHelper.LoadConfig();
            if (config == null || !config.IsConfigured())
            {
                Console.WriteLine("ERROR: appsettings.json 미설정. 먼저 설정을 완료하세요.");
                return;
            }

            Console.WriteLine("AgentId: " + config.AgentId);
            Console.WriteLine("ServerUrl: " + config.ServerUrl);

            var worker = new Worker(config);
            worker.StatusChanged += (s, status) =>
                Console.WriteLine("[{0}] 상태: {1}", DateTime.Now.ToString("HH:mm:ss"), status);
            worker.Start();

            var pipeServer = new StatusPipeServer(worker);
            pipeServer.Start();

            var exitEvent = new ManualResetEvent(false);
            Console.CancelKeyPress += (s2, e2) =>
            {
                e2.Cancel = true;
                exitEvent.Set();
            };

            Console.WriteLine("실행 중... Ctrl+C로 종료.");
            exitEvent.WaitOne();

            pipeServer.Stop();
            worker.Stop();
            Console.WriteLine("종료 완료.");
        }
    }
}
