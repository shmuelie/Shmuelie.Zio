---
title: Windows Resources
description: Inspect and stream unmanaged Win32 PE resources from Windows binaries as a read-only Zio IFileSystem with Shmuelie.Zio.Windows.
---

# Windows Resources

`Shmuelie.Zio.Windows` provides Windows-specific `IFileSystem` implementations backed by trim-safe, NativeAOT-compatible CsWin32 interop (`allowMarshaling: false` and `[UnmanagedCallersOnly]` callbacks).

## `ResourceFileSystem`

<xref:Shmuelie.Zio.Windows.ResourceFileSystem> loads a Windows PE binary (`.dll` or `.exe`) as a data file (`LOAD_LIBRARY_AS_DATAFILE | LOAD_LIBRARY_AS_IMAGE_RESOURCE`) without executing `DllMain`, and exposes its unmanaged Win32 resources under `/<Language>/<Name>.<Type>`:

```csharp
using Shmuelie.Zio.Windows;
using Zio;

if (OperatingSystem.IsWindowsVersionAtLeast(5, 1, 2600))
{
    string dllPath = Path.Combine(Environment.SystemDirectory, "kernel32.dll");
    using ResourceFileSystem fs = new(dllPath);

    foreach (UPath resourcePath in fs.EnumerateFiles(UPath.Root, "*", SearchOption.AllDirectories))
    {
        using Stream stream = fs.OpenFile(resourcePath, FileMode.Open, FileAccess.Read);
        Console.WriteLine($"{resourcePath}: {stream.Length} bytes");
    }
}
```

### Lifetime & Safety

- Integer resource IDs (`IS_INTRESOURCE`) are formatted as `#<id>` path segments.
- Streams returned by `OpenFile` ref-count the underlying native module handle (`SafeHandle.DangerousAddRef` / `DangerousRelease`) so an open stream remains safe to read even if the `ResourceFileSystem` is disposed before the stream.
