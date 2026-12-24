using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace AutoEqApo;

/// <summary>
/// Liga o app ao EqualizerAPO: o app escreve só em config\autoeq-ui.txt,
/// e o config.txt ganha uma linha "Include: autoeq-ui.txt" (uma vez, com permissão de administrador).
/// </summary>
public static class ApoConfig
{
    public const string FileName = "autoeq-ui.txt";

    public static string? ConfigDir { get; } = FindConfigDir();
    public static bool IsInstalled => ConfigDir != null;
    public static string OurFile => Path.Combine(ConfigDir!, FileName);
    public static string MainConfig => Path.Combine(ConfigDir!, "config.txt");

    static readonly Regex IncludeRx = new(@"^\s*Include:\s*autoeq-ui\.txt\s*$",
        RegexOptions.Multiline | RegexOptions.IgnoreCase);

    static string? FindConfigDir()
    {
        try
        {
            using var k = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64)
                                     .OpenSubKey(@"SOFTWARE\EqualizerAPO");
            if (k?.GetValue("ConfigPath") is string p && Directory.Exists(p)) return p;
        }
        catch { }
        const string fallback = @"C:\Program Files\EqualizerAPO\config";
        return Directory.Exists(fallback) ? fallback : null;
    }

    public static bool IsIncluded
    {
        get
        {
            try { return IsInstalled && File.Exists(MainConfig) && IncludeRx.IsMatch(File.ReadAllText(MainConfig)); }
            catch { return false; }
        }
    }

    public static bool CanWrite
    {
        get
        {
            if (!IsInstalled) return false;
            try { using var fs = new FileStream(OurFile, FileMode.OpenOrCreate, FileAccess.Write); return true; }
            catch { return false; }
        }
    }

    /// <summary>Tenta sem administrador (o instalador do EqualizerAPO costuma liberar a pasta config para usuários).</summary>
    static bool TrySetupDirect()
    {
        try
        {
            if (!File.Exists(OurFile)) File.WriteAllText(OurFile, Eq.DisabledText);
            if (!IsIncluded)
            {
                var text = File.Exists(MainConfig) ? File.ReadAllText(MainConfig) : "";
                var sep = text.Length == 0 || text.EndsWith('\n') ? "" : "\r\n";
                File.AppendAllText(MainConfig, sep + "Include: " + FileName + "\r\n");
            }
            return IsReady;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException) { return false; }
    }

    public static bool IsReady => IsInstalled && IsIncluded && CanWrite;

    /// <summary>Grava o perfil. Tenta de novo se o EqualizerAPO estiver lendo o arquivo bem na hora.</summary>
    public static void Write(string content)
    {
        for (int attempt = 1; ; attempt++)
        {
            try { File.WriteAllText(OurFile, content, new UTF8Encoding(false)); return; }
            catch (IOException) when (attempt < 6) { Thread.Sleep(20); }
        }
    }

    /// <summary>Roda um PowerShell elevado (UAC) que cria o arquivo, dá permissão ao usuário e adiciona o Include.</summary>
    public static bool RunSetup()
    {
        if (!IsInstalled) return false;
        if (TrySetupDirect()) return true;
        var sid = WindowsIdentity.GetCurrent().User!.Value;
        var script = """
            $ErrorActionPreference = 'Stop'
            $f = '__FILE__'
            $c = '__CONFIG__'
            if (-not (Test-Path -LiteralPath $f)) { New-Item -ItemType File -Path $f | Out-Null }
            icacls $f /grant '*__SID__:(M)' | Out-Null
            $t = ''
            if (Test-Path -LiteralPath $c) { $t = Get-Content -LiteralPath $c -Raw }
            if ($t -notmatch '(?im)^\s*Include:\s*autoeq-ui\.txt\s*$') { Add-Content -LiteralPath $c -Value "`r`nInclude: autoeq-ui.txt" }
            """
            .Replace("__FILE__", OurFile.Replace("'", "''"))
            .Replace("__CONFIG__", MainConfig.Replace("'", "''"))
            .Replace("__SID__", sid);

        var psi = new ProcessStartInfo("powershell.exe",
            "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -EncodedCommand " +
            Convert.ToBase64String(Encoding.Unicode.GetBytes(script)))
        {
            UseShellExecute = true,
            Verb = "runas",
            WindowStyle = ProcessWindowStyle.Hidden,
        };
        try
        {
            using var p = Process.Start(psi);
            p?.WaitForExit();
        }
        catch (Win32Exception) { return false; } // usuário cancelou o UAC
        return IsReady;
    }
}
