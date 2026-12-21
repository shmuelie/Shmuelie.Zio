using System.Globalization;
using Windows.Win32.Foundation;

namespace Shmuelie.Zio.Windows.Native;

internal readonly struct ResourceId : IEquatable<ResourceId>
{
    private readonly ushort numericId;
    private readonly string? stringName;

    private ResourceId(ushort numericId)
    {
        this.numericId = numericId;
        stringName = null;
    }

    private ResourceId(string stringName)
    {
        numericId = 0;
        this.stringName = stringName;
    }

    public bool IsIntResource => stringName is null;

    public ushort NumericId => numericId;

    public string? StringName => stringName;

    public static unsafe ResourceId FromPointer(char* ptr)
    {
        nuint raw = (nuint)ptr;
        if ((raw >> 16) == 0)
        {
            return new ResourceId((ushort)raw);
        }

        return new ResourceId(new PCWSTR(ptr).ToString());
    }

    public static unsafe ResourceId FromPointer(PCWSTR ptr) => FromPointer(ptr.Value);

    public static unsafe ResourceId FromPointer(PWSTR ptr) => FromPointer(ptr.Value);

    public string ToPathSegment()
    {
        string raw = stringName is not null
            ? stringName
            : $"#{numericId.ToString(CultureInfo.InvariantCulture)}";
        return raw.Replace('/', '-').Replace('\\', '-');
    }

    public bool Equals(ResourceId other) =>
        IsIntResource == other.IsIntResource
        && (IsIntResource
            ? numericId == other.numericId
            : string.Equals(stringName, other.stringName, StringComparison.OrdinalIgnoreCase));

    public override bool Equals(object? obj) => obj is ResourceId other && Equals(other);

    public override int GetHashCode() => IsIntResource
        ? HashCode.Combine(true, numericId)
        : HashCode.Combine(false, StringComparer.OrdinalIgnoreCase.GetHashCode(stringName!));

    public override string ToString() => ToPathSegment();
}