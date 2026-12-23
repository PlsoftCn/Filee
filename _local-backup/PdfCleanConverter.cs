// Word documents → PDF through the user's own pdfclean tool (tools/pdfclean, next to the checkout): Word's own
// exporter plus the page cleanup that drops the 学科网 "反盗版维权声明" page. When Word is not installed, or the tool is
// missing, the engine reports itself unavailable, so the route planner falls back to LibreOffice or the built-in
// writers and the conversion still happens.
//
// Local fork addition (PlsoftCn/Filee), not part of upstream. See 部署与备份手册.md → 「Word→PDF 走 pdfclean 引擎」.

using System.Runtime.Versioning;
using System.Security;
using Filee.Core.Conversion;
using Filee.Engines.Infrastructure;
using Microsoft.Win32;

namespace Filee.Engines.Office;

/// <summary>Word documents → PDF with Word plus the pdfclean page removal.</summary>
public sealed class PdfCleanConverter : IConverter
{
    /// <summary>Lower than anything else that reaches PDF, so a Word file picks this engine whenever it can run.</summary>
    private const int Cost = 4;

    /// <summary>The formats Word itself opens.</summary>
    private static readonly string[] WordFormats = ["doc", "docx", "docm", "dotx", "dotm"];

    private readonly Lock _lock = new();
    private Tool? _tool;
    private bool _located;

    public string Id => "pdfclean";
    public string DisplayName => "pdfclean (Word)";

    /// <summary>One at a time: every call starts its own Word, and Word is not made for two of those at once.</summary>
    public int MaxParallelism => 1;

    public IReadOnlyList<ConversionEdge> Edges { get; } =
        [.. WordFormats.Select(f => new ConversionEdge(f, "pdf", Cost))];

    public EngineStatus GetStatus()
    {
        if (!OperatingSystem.IsWindows())
            return EngineStatus.Unavailable("engine.reason.not_installed", "pdfclean needs Windows and Word");
        if (Locate() is null)
            return EngineStatus.Unavailable("engine.reason.not_installed", "tools/pdfclean/word2pdf_clean.py");
        if (WordVersion() is not { } word)
            return EngineStatus.Unavailable("engine.reason.not_installed", "Microsoft Word");
        return EngineStatus.Available("Word → PDF，删掉识别到的维权声明页", word);
    }

    public async Task<IReadOnlyList<string>> ConvertAsync(ConversionStep step, IProgress<double>? progress, CancellationToken cancellationToken)
    {
        var tool = Locate() ?? throw new InvalidOperationException("tools/pdfclean was not found.");
        if (WordVersion() is null)
            throw new InvalidOperationException("Microsoft Word was not found.");

        var output = step.Output.Allocate("pdf");
        if (output is null)
            return [];

        var folder = Path.Combine(step.WorkDirectory, "pdfclean");
        Directory.CreateDirectory(folder);
        progress?.Report(0.15);

        var result = await ProcessRunner.RunAsync(
            tool.Python,
            [tool.Script, step.InputPath, "-o", folder, "--engine", "word"],
            TimeSpan.FromMinutes(15),
            cancellationToken).ConfigureAwait(false);

        if (result.ExitCode != 0)
            throw new InvalidOperationException(
                "pdfclean failed: " + LastLine(result.StandardError.Length > 0 ? result.StandardError : result.StandardOutput));
        progress?.Report(0.8);

        var produced = Path.Combine(folder, Path.GetFileNameWithoutExtension(step.InputPath) + ".pdf");
        if (!File.Exists(produced))
            throw new InvalidOperationException("pdfclean wrote no PDF.");

        File.Move(produced, output, overwrite: true);
        progress?.Report(1);
        return [output];
    }

    private static string LastLine(string text)
    {
        var lines = text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return lines.Length > 0 ? lines[^1] : "";
    }

    /// <summary>The pdfclean tool: its script and the Python that has pypdf and pywin32.</summary>
    private sealed record Tool(string Python, string Script);

    /// <summary>
    /// Finds <c>tools/pdfclean/word2pdf_clean.py</c>: FILEE_PDFCLEAN_DIR when set, else the checkout this build runs
    /// from (walking up from the executable, which sits in <c>build-out\win-x64</c>). The virtual environment beside
    /// the script comes first, the PATH's Python after it.
    /// </summary>
    private Tool? Locate()
    {
        lock (_lock)
        {
            if (!_located)
            {
                _located = true;
                _tool = Find();
            }
            return _tool;
        }
    }

    private static Tool? Find()
    {
        foreach (var folder in Candidates())
        {
            var script = Path.Combine(folder, "word2pdf_clean.py");
            if (!File.Exists(script))
                continue;
            var venv = Path.Combine(folder, ".venv", "Scripts", "python.exe");
            var python = File.Exists(venv)
                ? venv
                : Environment.GetEnvironmentVariable("FILEE_PYTHON") is { Length: > 0 } chosen && File.Exists(chosen)
                    ? chosen
                    : null;
            if (python is not null)
                return new Tool(python, script);
        }
        return null;
    }

    private static IEnumerable<string> Candidates()
    {
        if (Environment.GetEnvironmentVariable("FILEE_PDFCLEAN_DIR") is { Length: > 0 } configured)
            yield return configured;

        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        for (var depth = 0; dir is not null && depth < 8; depth++, dir = dir.Parent)
            yield return Path.Combine(dir.FullName, "tools", "pdfclean");
    }

    /// <summary>
    /// The Word version registered on this PC ("Word 16.0"), or null when Word is not installed. The class is
    /// registered without Word, so it is only used where it can run.
    /// </summary>
    [SupportedOSPlatform("windows")]
    private static string? WordVersion()
    {
        try
        {
            using var key = Registry.ClassesRoot.OpenSubKey("Word.Application");
            if (key?.GetValue("CurVer") is not string curVer)
                return key is null ? null : "Word";
            var number = curVer.Replace("Word.Application.", "", StringComparison.OrdinalIgnoreCase).Trim();
            return number.Length > 0 ? "Word " + number + ".0" : "Word";
        }
        catch (Exception ex) when (ex is SecurityException or UnauthorizedAccessException or IOException)
        {
            return null;
        }
    }
}
