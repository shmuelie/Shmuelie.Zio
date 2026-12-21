using System.Globalization;
using System.Runtime.Versioning;
using Windows.Win32;
using Windows.Win32.Foundation;

namespace Shmuelie.Zio.Windows.Native;

[SupportedOSPlatform("windows5.1.2600")]
internal static class Win32Helpers
{
    public const int StackBufferLength = 256;

    public static unsafe string GetLanguageName(ushort wLang)
    {
        Span<char> buffer = stackalloc char[StackBufferLength];
        fixed (char* ptr = buffer)
        {
            uint length = PInvoke.VerLanguageName(wLang, new PWSTR(ptr), (uint)buffer.Length);
            if (length > 0 && length < buffer.Length)
            {
                return new string(buffer[..(int)length]);
            }
        }

        return $"0x{wLang.ToString("X4", CultureInfo.InvariantCulture)}";
    }
}