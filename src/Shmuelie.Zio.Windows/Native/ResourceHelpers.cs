using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Windows.Win32;
using Windows.Win32.Foundation;

namespace Shmuelie.Zio.Windows.Native;

[SupportedOSPlatform("windows5.1.2600")]
internal static unsafe class ResourceHelpers
{
    public static IReadOnlyList<(ResourceId Type, ResourceId Name, ushort Language)> GetResources(SafeLibraryHandle module)
    {
        List<(ResourceId Type, ResourceId Name, ushort Language)> resources = [];
        GCHandle handle = GCHandle.Alloc(resources);
        bool refAdded = false;
        try
        {
            module.DangerousAddRef(ref refAdded);
            BOOL ok = PInvoke.EnumResourceTypes(
                module.AsHModule(),
                &EnumTypesCallback,
                GCHandle.ToIntPtr(handle));

            if (!ok)
            {
                int error = Marshal.GetLastPInvokeError();
                if (error != (int)WIN32_ERROR.ERROR_RESOURCE_TYPE_NOT_FOUND
                    && error != (int)WIN32_ERROR.ERROR_RESOURCE_DATA_NOT_FOUND
                    && error != (int)WIN32_ERROR.ERROR_RESOURCE_NAME_NOT_FOUND)
                {
                    throw new Win32Exception(error);
                }
            }

            return resources;
        }
        finally
        {
            if (refAdded)
            {
                module.DangerousRelease();
            }

            if (handle.IsAllocated)
            {
                handle.Free();
            }
        }
    }

    public static HRSRC FindResource(SafeLibraryHandle module, ResourceId type, ResourceId name, ushort language)
    {
        bool refAdded = false;
        try
        {
            module.DangerousAddRef(ref refAdded);
            HMODULE hModule = module.AsHModule();

            if (type.IsIntResource && name.IsIntResource)
            {
                return PInvoke.FindResourceEx(hModule, new PCWSTR((char*)type.NumericId), new PCWSTR((char*)name.NumericId), language);
            }

            if (type.IsIntResource)
            {
                fixed (char* pName = name.StringName)
                {
                    return PInvoke.FindResourceEx(hModule, new PCWSTR((char*)type.NumericId), new PCWSTR(pName), language);
                }
            }

            if (name.IsIntResource)
            {
                fixed (char* pType = type.StringName)
                {
                    return PInvoke.FindResourceEx(hModule, new PCWSTR(pType), new PCWSTR((char*)name.NumericId), language);
                }
            }

            fixed (char* pType = type.StringName)
            fixed (char* pName = name.StringName)
            {
                return PInvoke.FindResourceEx(hModule, new PCWSTR(pType), new PCWSTR(pName), language);
            }
        }
        finally
        {
            if (refAdded)
            {
                module.DangerousRelease();
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static BOOL EnumTypesCallback(HMODULE hModule, PWSTR lpType, nint lParam)
    {
        BOOL ok = PInvoke.EnumResourceNames(hModule, new PCWSTR(lpType.Value), &EnumNamesCallback, lParam);
        if (!ok)
        {
            int error = Marshal.GetLastPInvokeError();
            if (error == (int)WIN32_ERROR.ERROR_RESOURCE_NAME_NOT_FOUND
                || error == (int)WIN32_ERROR.ERROR_RESOURCE_TYPE_NOT_FOUND)
            {
                return true;
            }
        }

        return ok;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static BOOL EnumNamesCallback(HMODULE hModule, PCWSTR lpType, PWSTR lpName, nint lParam)
    {
        BOOL ok = PInvoke.EnumResourceLanguages(hModule, lpType, new PCWSTR(lpName.Value), &EnumLanguagesCallback, lParam);
        if (!ok)
        {
            int error = Marshal.GetLastPInvokeError();
            if (error == (int)WIN32_ERROR.ERROR_RESOURCE_NAME_NOT_FOUND
                || error == (int)WIN32_ERROR.ERROR_RESOURCE_TYPE_NOT_FOUND)
            {
                return true;
            }
        }

        return ok;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static BOOL EnumLanguagesCallback(HMODULE hModule, PCWSTR lpType, PCWSTR lpName, ushort wLanguage, nint lParam)
    {
        GCHandle handle = GCHandle.FromIntPtr(lParam);
        if (handle.Target is List<(ResourceId Type, ResourceId Name, ushort Language)> resources)
        {
            resources.Add((ResourceId.FromPointer(lpType), ResourceId.FromPointer(lpName), wLanguage));
            return true;
        }

        return false;
    }
}