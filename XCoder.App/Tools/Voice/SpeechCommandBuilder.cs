using System;
using System.Text;

namespace NewLife.XCoder.Tools.Voice;

/// <summary>跨平台语音合成命令构建</summary>
/// <remarks>
/// Windows 走 SAPI（由系统语音组件直接播报），Linux 走 espeak，macOS 走 say。
/// 这里只负责构建命令与转义，真正执行由调用方决定，便于测试与在无语音环境降级。
/// </remarks>
public static class SpeechCommandBuilder
{
    /// <summary>构建朗读命令</summary>
    /// <param name="isWindows">是否 Windows</param>
    /// <param name="isMacOS">是否 macOS</param>
    /// <param name="text">要朗读的文本</param>
    /// <param name="outputFile">导出音频文件路径，可为空</param>
    /// <returns>命令行文本（含可执行文件名）</returns>
    public static String Build(Boolean isWindows, Boolean isMacOS, String text, String? outputFile = null)
    {
        if (String.IsNullOrWhiteSpace(text)) throw new ArgumentException("朗读文本不能为空", nameof(text));

        var safe = Escape(text);

        if (isWindows)
        {
            // Windows 用 PowerShell 调 SAPI，避免额外依赖
            var speak = $"Add-Type -AssemblyName System.Speech;$s=New-Object System.Speech.Synthesis.SpeechSynthesizer;$s.Speak('{safe}')";

            return $"powershell -NoProfile -Command \"{speak}\"";
        }

        if (isMacOS)
        {
            var file = String.IsNullOrWhiteSpace(outputFile) ? "" : $" -o \"{outputFile!.Trim()}\"";

            return $"say \"{safe}\"{file}";
        }

        var espeakFile = String.IsNullOrWhiteSpace(outputFile) ? "" : $" -w \"{outputFile!.Trim()}\"";

        return $"espeak -v zh \"{safe}\"{espeakFile}";
    }

    /// <summary>构建可用语音引擎检查命令，用于缺依赖时提示安装</summary>
    /// <param name="isWindows">是否 Windows</param>
    /// <param name="isMacOS">是否 macOS</param>
    /// <returns>命令行文本</returns>
    public static String BuildProbe(Boolean isWindows, Boolean isMacOS)
    {
        if (isWindows) return "powershell -NoProfile -Command \"Add-Type -AssemblyName System.Speech; (New-Object System.Speech.Synthesis.SpeechSynthesizer).GetInstalledVoices().Count\"";

        return isMacOS ? "say -v ?" : "espeak --voices=zh";
    }

    private static String Escape(String text)
    {
        var sb = new StringBuilder(text.Length + 8);
        foreach (var ch in text.Trim())
        {
            switch (ch)
            {
                case '\'': sb.Append("''"); break;
                case '"': sb.Append("\\\""); break;
                case '\r':
                case '\n': sb.Append(' '); break;
                default: sb.Append(ch); break;
            }
        }

        return sb.ToString();
    }
}
