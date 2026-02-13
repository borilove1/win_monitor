using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Threading;
using Newtonsoft.Json;

namespace WinMonitor.AgentService
{
    public class StatusPipeServer
    {
        private readonly Worker _worker;
        private volatile bool _running;
        private Thread _listenThread;

        private const string PipeName = "WinMonitorAgentStatus";

        public StatusPipeServer(Worker worker)
        {
            _worker = worker;
        }

        public void Start()
        {
            _running = true;
            _listenThread = new Thread(ListenLoop);
            _listenThread.IsBackground = true;
            _listenThread.Start();
        }

        public void Stop()
        {
            _running = false;
        }

        private void ListenLoop()
        {
            while (_running)
            {
                NamedPipeServerStream pipe = null;
                try
                {
                    pipe = new NamedPipeServerStream(PipeName,
                        PipeDirection.InOut,
                        NamedPipeServerStream.MaxAllowedServerInstances,
                        PipeTransmissionMode.Byte,
                        PipeOptions.None);

                    pipe.WaitForConnection();

                    using (var reader = new StreamReader(pipe))
                    using (var writer = new StreamWriter(pipe))
                    {
                        writer.AutoFlush = true;
                        var request = reader.ReadLine();

                        if (request == "STATUS")
                        {
                            var status = _worker.GetCurrentStatus();
                            var json = JsonConvert.SerializeObject(status);
                            writer.WriteLine(json);
                        }
                        else if (request == "LOGS")
                        {
                            var lines = ReadRecentLogs(100);
                            var json = JsonConvert.SerializeObject(lines);
                            writer.WriteLine(json);
                        }
                        else if (request == "CONFIG_RELOAD")
                        {
                            var config = ConfigHelper.LoadConfig();
                            if (config != null && config.IsConfigured())
                            {
                                _worker.UpdateConfig(config);
                                writer.WriteLine("{\"result\":\"ok\"}");
                                Logger.Log("Named Pipe를 통해 설정 재로드 완료.");
                            }
                            else
                            {
                                writer.WriteLine("{\"result\":\"error\",\"message\":\"Invalid config\"}");
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    if (_running)
                        Logger.Log("Pipe 서버 오류: " + ex.Message);
                }
                finally
                {
                    try { pipe?.Dispose(); } catch { }
                }
            }
        }

        private string[] ReadRecentLogs(int maxLines)
        {
            try
            {
                var logDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logs");
                if (!Directory.Exists(logDir)) return new string[0];

                var logFile = Path.Combine(logDir, DateTime.Now.ToString("yyyy-MM-dd") + ".log");
                if (!File.Exists(logFile)) return new string[0];

                var allLines = File.ReadAllLines(logFile);
                return allLines.Length <= maxLines
                    ? allLines
                    : allLines.Skip(allLines.Length - maxLines).ToArray();
            }
            catch
            {
                return new string[0];
            }
        }
    }
}
