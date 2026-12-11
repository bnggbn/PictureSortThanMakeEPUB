using System.IO.Compression;
using System.Text.RegularExpressions;

sealed class ImageSource : IDisposable
{
    private static readonly HashSet<string> SupportedExtensions =
        new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp" };
    private static readonly Regex NumberParts = new("([0-9]+)");
    private static readonly Comparer<string[]> PageOrder = Comparer<string[]>.Create(CompareParts);

    private readonly ZipArchive? archive;

    public ImageSource(string path)
    {
        if (Directory.Exists(path))
        {
            Images = Sort(Directory.EnumerateFiles(path)
                .Select(file => new ImageEntry(Path.GetFileName(file), () => File.OpenRead(file))));
            return;
        }

        archive = ZipFile.OpenRead(path);
        Images = Sort(archive.Entries
            .Where(entry => entry.Name.Length > 0 &&
                !entry.FullName.StartsWith("__MACOSX/", StringComparison.OrdinalIgnoreCase) &&
                !entry.Name.StartsWith("._", StringComparison.Ordinal))
            .Select(entry => new ImageEntry(entry.FullName, entry.Open)));
    }

    public IEnumerable<ImageEntry> Images { get; }

    private static IEnumerable<ImageEntry> Sort(IEnumerable<ImageEntry> images)
    {
        return images.Where(image => SupportedExtensions.Contains(Path.GetExtension(image.Name)))
            .OrderBy(image => NumberParts.Split(Path.ChangeExtension(image.Name, null)), PageOrder)
            .ThenBy(image => image.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(image => image.Name, StringComparer.Ordinal);
    }

    private static int CompareParts(string[] left, string[] right)
    {
        for (int index = 0; index < Math.Min(left.Length, right.Length); index++)
        {
            int comparison;
            if (index % 2 == 0)
            {
                comparison = StringComparer.OrdinalIgnoreCase.Compare(left[index], right[index]);
            }
            else
            {
                ReadOnlySpan<char> leftNumber = left[index].AsSpan().TrimStart('0');
                ReadOnlySpan<char> rightNumber = right[index].AsSpan().TrimStart('0');
                comparison = leftNumber.Length.CompareTo(rightNumber.Length);
                if (comparison == 0)
                    comparison = leftNumber.SequenceCompareTo(rightNumber);
            }

            if (comparison != 0)
                return comparison;
        }

        return left.Length.CompareTo(right.Length);
    }

    public void Dispose() => archive?.Dispose();
}

sealed record ImageEntry(string Name, Func<Stream> Open);
