using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Windows.Win32;
using Windows.Win32.Foundation;

namespace Shmuelie.Zio.Windows.Native;

[SupportedOSPlatform("windows5.1.2600")]
internal sealed unsafe class SafeLibraryHandle : SafeHandle
{
    public SafeLibraryHandle(HMODULE handle)
        : base(IntPtr.Zero, ownsHandle: true)
    {
        SetHandle((nint)handle.Value);
    }

    public override bool IsInvalid => handle == IntPtr.Zero;

    public HMODULE AsHModule() => new((void*)handle);

    protected override bool ReleaseHandle() => PInvoke.FreeLibrary(new HMODULE((void*)handle));
}