using System;
using System.Collections;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using Microsoft.Win32.SafeHandles;

internal static class CivicObserverLauncher
{
    private const string Steam = @"C:\Program Files (x86)\Steam\steam.exe";
    private const string Game = @"D:\SteamLibrary\steamapps\common\Cities Skylines II\Cities2.exe";
    private const string BinaryHash = "7D8D05B2DAD1811FE0B4A7A5B9372E78F8775E74233D99C635EBD0586BBA625E";
#if DECISION
    private const string Model = "nemotron-3.5-decision:8b";
    private const string ModelHash = "a01f9cae46227aab17804d269468312f3cce55d6592cb420ee19081c13e32f52";
#else
    private const string Model = "nemotron-mini:latest";
    private const string ModelHash = "ed76ab18784f5a01c9ec5b3c250e964d4f9c7a983e59ba041bb995f0fe2e8fb3";
#endif
    private const int Port = 11434;
    private const string Host = "127.0.0.1:11434";

    [STAThread]
    private static int Main()
    {
        try
        {
            bool first;
            using (new Mutex(false, @"Local\PoliticalEconomy.CivicObserverLauncher", out first))
            {
                if (first) Launch();
            }
            return 0;
        }
        catch (Exception error)
        {
            // All owned process handles and the job are closed before displaying an error.
            MessageBox(IntPtr.Zero, error.Message, "Cities II and Nemotron", 0x10);
            return 1;
        }
    }

    private static void Launch()
    {
        string root = Environment.ExpandEnvironmentVariables(@"%USERPROFILE%\Documents\PoliticalEconomy\Inference");
        string binary = Path.Combine(root, @"v0.40.26\ollama.exe");
        foreach (string path in new[] { binary, Steam, Game })
            if (!File.Exists(path)) throw new FileNotFoundException("Required file missing: " + path);
        using (Process existing = FindGame())
            if (existing != null) throw new InvalidOperationException("Close Cities II before using this shortcut.");
        foreach (IPEndPoint listener in IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners())
            if (listener.Port == Port)
                throw new InvalidOperationException("Port 11434 is already in use. The existing service was left alone.");

        ProcessStartInfo start = new ProcessStartInfo(binary, "serve");
        start.UseShellExecute = false;
        start.CreateNoWindow = true;
        start.WorkingDirectory = Path.GetDirectoryName(binary);
        foreach (string key in new ArrayList(start.EnvironmentVariables.Keys))
            if (key.StartsWith("OLLAMA_", StringComparison.OrdinalIgnoreCase)) start.EnvironmentVariables.Remove(key);
        start.EnvironmentVariables["OLLAMA_HOST"] = Host;
        start.EnvironmentVariables["OLLAMA_MODELS"] = Path.Combine(root, "models");
        start.EnvironmentVariables["OLLAMA_NO_CLOUD"] = "1";
        start.EnvironmentVariables["OLLAMA_CONTEXT_LENGTH"] = "2048";
        start.EnvironmentVariables["OLLAMA_NUM_PARALLEL"] = "1";
        start.EnvironmentVariables["OLLAMA_MAX_LOADED_MODELS"] = "1";
        start.EnvironmentVariables["OLLAMA_KEEP_ALIVE"] = "15m";

        // Only this invocation of Ollama and its workers belong to the job. Steam stays outside.
        using (SafeFileHandle job = CreateJobObject(IntPtr.Zero, null))
        {
            const int JobObjectExtendedLimitInformation = 9;
            JobLimits limits = new JobLimits { LimitFlags = 0x2000 }; // JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE
            if (job.IsInvalid || !SetInformationJobObject(job, JobObjectExtendedLimitInformation,
                    ref limits, Marshal.SizeOf(typeof(JobLimits)))) throw new Win32Exception();
            using (Process server = StartVerified(start))
            {
                if (!AssignProcessToJobObject(job, server.Handle))
                {
                    Win32Exception reason = new Win32Exception();
                    if (!server.HasExited) server.Kill();
                    throw reason;
                }
                WaitForModel(server);
                using (Process steam = Process.Start(new ProcessStartInfo(Steam, "-applaunch 949230")
                    { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(Steam) })) { }
                WatchGame(server);
            }
        }
    }

    private static Process StartVerified(ProcessStartInfo start)
    {
        using (FileStream file = File.Open(start.FileName, FileMode.Open, FileAccess.Read, FileShare.Read))
        using (SHA256 hash = SHA256.Create())
        {
            string actual = BitConverter.ToString(hash.ComputeHash(file)).Replace("-", "");
            if (actual != BinaryHash) throw new InvalidDataException("The local Ollama executable failed SHA-256 verification.");
            return Process.Start(start);
        }
    }

    private static Process FindGame()
    {
        foreach (Process candidate in Process.GetProcessesByName("Cities2"))
        {
            bool matched = false;
            try
            {
                if (candidate.HasExited) continue;
                if (!String.Equals(candidate.MainModule.FileName, Game, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Cities2 is running from a different installation.");
                matched = true;
                return candidate;
            }
            finally { if (!matched) candidate.Dispose(); }
        }
        return null;
    }

    private static void WatchGame(Process server)
    {
        Stopwatch elapsed = Stopwatch.StartNew();
        while (elapsed.Elapsed < TimeSpan.FromMinutes(10))
        {
            if (server.WaitForExit(500)) throw new InvalidOperationException("Nemotron stopped before Cities II started.");
            using (Process game = FindGame())
            {
                if (game == null) continue;
                while (!game.WaitForExit(1000))
                    if (server.HasExited) throw new InvalidOperationException("Nemotron stopped unexpectedly. Cities II was left running.");
                return;
            }
        }
        throw new TimeoutException("Cities II did not start within ten minutes. Nemotron has stopped. Choose Play when the Paradox launcher opens.");
    }

    [DataContract]
    private sealed class Tags
    {
        [DataMember(Name = "models")] public ModelTag[] Models { get; set; }
    }

    [DataContract]
    private sealed class ModelTag
    {
        [DataMember(Name = "name")] public string Name { get; set; }
        [DataMember(Name = "digest")] public string Digest { get; set; }
    }

#if DECISION
    [DataContract]
    private sealed class DecisionResult
    {
        [DataMember(Name = "model")] public string Model { get; set; }
        [DataMember(Name = "answers")] public DecisionAnswers Answers { get; set; }
        [DataMember(Name = "error")] public object Error { get; set; }
    }

    [DataContract]
    private sealed class DecisionAnswers
    {
        [DataMember(Name = "warmup")] public DecisionAnswer Warmup { get; set; }
    }

    [DataContract]
    private sealed class DecisionAnswer
    {
        [DataMember(Name = "type")] public string Type { get; set; }
        [DataMember(Name = "choice")] public string Choice { get; set; }
    }
#else
    [DataContract]
    private sealed class LoadResult
    {
        [DataMember(Name = "done")] public bool Done { get; set; }
        [DataMember(Name = "done_reason")] public string Reason { get; set; }
    }
#endif

    private static void WaitForModel(Process server)
    {
        Stopwatch elapsed = Stopwatch.StartNew();
        while (!OwnsListener(server))
        {
            if (elapsed.Elapsed >= TimeSpan.FromSeconds(30))
                throw new TimeoutException("The private Nemotron service did not become ready.");
            server.WaitForExit(200);
        }
        Tags tags = Request<Tags>("/api/tags", null, 10000);
        if (tags.Models == null || !Array.Exists(tags.Models, entry => entry.Name == Model && entry.Digest == ModelHash))
            throw new InvalidDataException("The installed Nemotron model is missing or its digest has changed.");
        if (!OwnsListener(server)) throw new InvalidOperationException("The private listener closed before model load.");
#if DECISION
        // Exercise the choice endpoint with synthetic state. The mod's model selection stays independent.
        const string probe = "{\"model\":\"" + Model + "\",\"state\":\"The shop is open.\"," +
            "\"questions\":{\"warmup\":{\"type\":\"choice\",\"instructions\":\"Is the shop open or closed?\"," +
            "\"criteria\":{\"open\":\"The shop is open.\",\"closed\":\"The shop is closed.\"}}}}";
        DecisionResult result = Request<DecisionResult>("/v1/systemone", probe, 120000);
        if (result == null || result.Error != null || result.Model != Model || result.Answers == null ||
            result.Answers.Warmup == null || result.Answers.Warmup.Type != "choice" ||
            result.Answers.Warmup.Choice != "open" || !OwnsListener(server))
            throw new InvalidOperationException("Nemotron Decision failed the local startup choice check.");
#else
        // An empty prompt preloads the verified local model without generating text.
        LoadResult load = Request<LoadResult>("/api/generate", "{\"model\":\"" + Model + "\",\"stream\":false}", 120000);
        if (!load.Done || load.Reason != "load" || !OwnsListener(server))
            throw new InvalidOperationException("Nemotron did not confirm a successful model load.");
#endif
    }

    private static T Request<T>(string path, string body, int timeout)
    {
        HttpWebRequest request = (HttpWebRequest)WebRequest.Create("http://" + Host + path);
        request.Proxy = null;
        request.AllowAutoRedirect = false;
        request.KeepAlive = false;
        request.Timeout = request.ReadWriteTimeout = timeout;
        if (body != null)
        {
            byte[] data = Encoding.UTF8.GetBytes(body);
            request.Method = "POST";
            request.ContentType = "application/json";
            request.ContentLength = data.Length;
            using (Stream output = request.GetRequestStream()) output.Write(data, 0, data.Length);
        }
        using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
        using (Stream input = response.GetResponseStream())
        {
            if (response.StatusCode != HttpStatusCode.OK) throw new InvalidDataException("Unexpected Ollama response.");
            return (T)new DataContractJsonSerializer(typeof(T)).ReadObject(input);
        }
    }

    private static bool OwnsListener(Process server)
    {
        if (server.HasExited) throw new InvalidOperationException("Ollama exited during startup.");
        // TCP_TABLE_OWNER_PID_LISTENER for AF_INET. Reject a competing bind after the initial port check.
        int bytes = 0;
        byte[] table = null;
        int result;
        while ((result = GetExtendedTcpTable(table, ref bytes, false, 2, 3, 0)) == 122)
            table = new byte[bytes]; // ERROR_INSUFFICIENT_BUFFER
        if (result != 0) throw new Win32Exception(result);
        int count = BitConverter.ToInt32(table, 0);
        bool owned = false;
        for (int row = 0; row < count; row++)
        {
            int offset = 4 + row * 24; // DWORD count followed by MIB_TCPROW_OWNER_PID records.
            if ((table[offset + 8] * 256 + table[offset + 9]) != Port) continue;
            if (BitConverter.ToInt32(table, offset + 20) != server.Id ||
                BitConverter.ToUInt32(table, offset + 4) != 0x0100007F) // 127.0.0.1 on Windows x64
                throw new InvalidOperationException("Unexpected listener on port 11434. No other service was stopped.");
            owned = true;
        }
        return owned && !server.HasExited;
    }

    // Win64 JOBOBJECT_EXTENDED_LIMIT_INFORMATION. Only BasicLimitInformation.LimitFlags is set.
    [StructLayout(LayoutKind.Explicit, Size = 144)]
    private struct JobLimits
    {
        [FieldOffset(16)] public uint LimitFlags;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle CreateJobObject(IntPtr attributes, string name);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool SetInformationJobObject(SafeFileHandle job, int type, ref JobLimits limits, int length);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool AssignProcessToJobObject(SafeFileHandle job, IntPtr process);
    [DllImport("iphlpapi.dll")]
    private static extern int GetExtendedTcpTable([Out] byte[] table, ref int size, bool sort, int family, int type, int reserved);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int MessageBox(IntPtr owner, string text, string title, uint flags);
}
