const string defaultInput = @"D:\dl\makepdf\src";
const string defaultOutput = @"D:\dl\makepdf\output\book.pdf";

if (args.Length == 1 && args[0] is "-h" or "--help")
{
    ShowUsage(Console.Out);
    return 0;
}

try
{
    if (args.Length > 0 && args[0] == "-r")
    {
        string[] folders = args.Skip(1).Where(arg => arg != "--overwrite").ToArray();
        if (args.Length <= 3 && folders.Length <= 1 &&
            (folders.Length == 0 || !folders[0].StartsWith('-')))
            return ConvertArchives(folders.FirstOrDefault() ?? defaultInput, args.Contains("--overwrite"));

        ShowUsage(Console.Error);
        return 1;
    }

    if (args.Length > 2 || (args.Length > 0 && args[0].StartsWith('-')))
    {
        ShowUsage(Console.Error);
        return 1;
    }

    string defaultZip = defaultInput + ".zip";
    string input = args.Length == 0 ? defaultInput : args[0];
    if (args.Length == 0 && !Directory.Exists(input) && File.Exists(defaultZip))
        input = defaultZip;

    string output = args.Length switch
    {
        0 => defaultOutput,
        1 => Path.ChangeExtension(Path.TrimEndingDirectorySeparator(Path.GetFullPath(input)), ".pdf"),
        _ => args[1]
    };
    ConvertImages(input, output);
    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"轉換失敗: {ex.Message}");
    return 1;
}

static void ShowUsage(TextWriter writer)
{
    writer.WriteLine("單檔轉換  dotnet run -- <圖片資料夾、ZIP 或 CBZ> [輸出.pdf 或 輸出.epub]");
    writer.WriteLine("批次轉換  dotnet run -- -r [資料夾] [--overwrite]");
    writer.WriteLine("預設輸出 PDF。批次會掃描子資料夾，並在壓縮檔旁輸出同名 PDF。");
    writer.WriteLine("批次預設略過已有的 PDF，加上 --overwrite 可重新產生。");
}

static int ConvertArchives(string folder, bool overwrite)
{
    var options = new EnumerationOptions
    {
        RecurseSubdirectories = true,
        AttributesToSkip = FileAttributes.ReparsePoint,
        IgnoreInaccessible = false
    };
    string[] archives = Directory.EnumerateFiles(Path.GetFullPath(folder), "*", options)
        .Where(file => Path.GetExtension(file).ToLowerInvariant() is ".zip" or ".cbz")
        .OrderBy(file => file, StringComparer.OrdinalIgnoreCase)
        .ThenBy(file => file, StringComparer.Ordinal)
        .ToArray();
    if (archives.Length == 0)
        throw new InvalidDataException($"資料夾內沒有找到 ZIP 或 CBZ: {folder}");

    var outputCounts = archives.GroupBy(archive => Path.ChangeExtension(archive, ".pdf"),
            StringComparer.OrdinalIgnoreCase)
        .ToDictionary(group => group.Key, group => group.Count(), StringComparer.OrdinalIgnoreCase);
    int successes = 0;
    int skipped = 0;
    int failures = 0;
    foreach (string archive in archives)
    {
        string output = Path.ChangeExtension(archive, ".pdf");
        if (outputCounts[output] > 1)
            output = archive + ".pdf";
        if (!overwrite && File.Exists(output))
        {
            skipped++;
            Console.WriteLine($"略過已有的 PDF: {output}");
            continue;
        }

        try
        {
            ConvertImages(archive, output);
            successes++;
        }
        catch (Exception ex)
        {
            failures++;
            Console.Error.WriteLine($"轉換失敗 ({archive}): {ex.Message}");
        }
    }

    Console.WriteLine($"批次完成，成功 {successes} 個，略過 {skipped} 個，失敗 {failures} 個");
    return failures == 0 ? 0 : 1;
}

static void ConvertImages(string input, string output)
{
    string extension = Path.GetExtension(output).ToLowerInvariant();
    if (extension is not (".pdf" or ".epub"))
        throw new ArgumentException("輸出副檔名必須是 .pdf 或 .epub");

    using var source = new ImageSource(input);
    var images = source.Images.ToArray();
    if (images.Length == 0)
        throw new InvalidDataException("輸入中沒有找到圖片");

    Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output))!);
    if (extension == ".epub")
        EpubMaker.Make(images, output);
    else
        new Program_makePDF().work(images, output);

    Console.WriteLine($"已產生 {output}，共 {images.Length} 頁");
}
