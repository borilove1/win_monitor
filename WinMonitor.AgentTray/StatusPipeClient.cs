using System;
using System.IO;
using System.IO.Pipes;
using Newtonsoft.Json;
using WinMonitor.Common.Models;

namespace WinMonitor.AgentTray
{
    /// <summary>
    /// Named Pipe 클라이언트: AgentService의 StatusPipeServer에 연결하여 상태 조회/설정 재로드
    /// </summary>
    public class StatusPipeClient
    {
        private const string PipeName = "WinMonitorAgentStatus";

        public WorkerStatus GetStatus()
        {
            try
            {
                using (var pipe = new NamedPipeClientStream(".", PipeName, PipeDirection.InOut))
                {
                    pipe.Connect(2000);
                    var writer = new StreamWriter(pipe, System.Text.Encoding.UTF8, 1024, true);
                    var reader = new StreamReader(pipe, System.Text.Encoding.UTF8, false, 1024, true);
                    writer.AutoFlush = true;
                    writer.WriteLine("STATUS");
                    writer.Flush();
                    var json = reader.ReadLine();
                    writer.Dispose();
                    reader.Dispose();
                    if (string.IsNullOrEmpty(json)) return null;
                    return JsonConvert.DeserializeObject<WorkerStatus>(json);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Pipe error: " + ex.Message);
                return null;
            }
        }

        public string[] GetLogs()
        {
            try
            {
                using (var pipe = new NamedPipeClientStream(".", PipeName, PipeDirection.InOut))
                {
                    pipe.Connect(2000);
                    var writer = new StreamWriter(pipe, System.Text.Encoding.UTF8, 1024, true);
                    var reader = new StreamReader(pipe, System.Text.Encoding.UTF8, false, 1024, true);
                    writer.AutoFlush = true;
                    writer.WriteLine("LOGS");
                    writer.Flush();
                    var json = reader.ReadLine();
                    writer.Dispose();
                    reader.Dispose();
                    return JsonConvert.DeserializeObject<string[]>(json) ?? new string[0];
                }
            }
            catch
            {
                return new string[0];
            }
        }

        public bool SendConfigReload()
        {
            try
            {
                using (var pipe = new NamedPipeClientStream(".", PipeName, PipeDirection.InOut))
                {
                    pipe.Connect(2000);
                    var writer = new StreamWriter(pipe, System.Text.Encoding.UTF8, 1024, true);
                    var reader = new StreamReader(pipe, System.Text.Encoding.UTF8, false, 1024, true);
                    writer.AutoFlush = true;
                    writer.WriteLine("CONFIG_RELOAD");
                    writer.Flush();
                    var response = reader.ReadLine();
                    writer.Dispose();
                    reader.Dispose();
                    return response != null && response.Contains("\"ok\"");
                }
            }
            catch
            {
                return false;
            }
        }
    }
}
