using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

class EpubMaker
{
    static void Main()
    {
        string inputFolder = @"D:\dl\makeepub\src";
        string outputEpub = @"D:\dl\makeepub\output\book.epub";
        
        // 讀取並排序圖片
        string[] supportedExts = { ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp" };
        var imageFiles = Directory.GetFiles(inputFolder)
            .Where(f => supportedExts.Contains(Path.GetExtension(f).ToLower()))
            .OrderBy(f => {
                var match = Regex.Match(Path.GetFileNameWithoutExtension(f), @"\d+");
                return match.Success ? int.Parse(match.Value) : 999999;
            })
            .ToArray();
        
        if (imageFiles.Length == 0)
        {
            Console.WriteLine("沒有圖片");
            return;
        }
        
        // 創建臨時目錄結構
        string tempDir = Path.Combine(Path.GetTempPath(), "epub_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        Directory.CreateDirectory(Path.Combine(tempDir, "META-INF"));
        Directory.CreateDirectory(Path.Combine(tempDir, "OEBPS"));
        Directory.CreateDirectory(Path.Combine(tempDir, "OEBPS", "images"));
        
        try
        {
            // 1. mimetype (必須是第一個文件,無壓縮)
            File.WriteAllText(Path.Combine(tempDir, "mimetype"), "application/epub+zip", Encoding.ASCII);
            
            // 2. META-INF/container.xml
            string containerXml = @"<?xml version=""1.0""?>
<container version=""1.0"" xmlns=""urn:oasis:names:tc:opendocument:xmlns:container"">
  <rootfiles>
    <rootfile full-path=""OEBPS/content.opf"" media-type=""application/oebps-package+xml""/>
  </rootfiles>
</container>";
            File.WriteAllText(Path.Combine(tempDir, "META-INF", "container.xml"), containerXml);
            
            // 3. 複製圖片並生成 HTML 頁面
            var manifestItems = new StringBuilder();
            var spineItems = new StringBuilder();
            var navItems = new StringBuilder();
            
            for (int i = 0; i < imageFiles.Length; i++)
            {
                string imgFile = imageFiles[i];
                string ext = Path.GetExtension(imgFile).ToLower();
                string newImgName = $"img_{i:D4}{ext}";
                string htmlName = $"page_{i:D4}.xhtml";
                
                // 複製圖片
                File.Copy(imgFile, Path.Combine(tempDir, "OEBPS", "images", newImgName));
                
                // 生成 HTML 頁面
                string pageHtml = $@"<?xml version=""1.0"" encoding=""UTF-8""?>
<!DOCTYPE html>
<html xmlns=""http://www.w3.org/1999/xhtml"">
<head>
  <title>Page {i + 1}</title>
  <style>
    body {{ margin: 0; padding: 0; text-align: center; }}
    img {{ max-width: 100%; max-height: 100vh; }}
  </style>
</head>
<body>
  <img src=""images/{newImgName}"" alt=""Page {i + 1}""/>
</body>
</html>";
                File.WriteAllText(Path.Combine(tempDir, "OEBPS", htmlName), pageHtml);
                
                // manifest 條目
                string mediaType = ext == ".png" ? "image/png" : 
                                 ext == ".gif" ? "image/gif" : "image/jpeg";
                manifestItems.AppendLine($"    <item id=\"img{i}\" href=\"images/{newImgName}\" media-type=\"{mediaType}\"/>");
                manifestItems.AppendLine($"    <item id=\"page{i}\" href=\"{htmlName}\" media-type=\"application/xhtml+xml\"/>");
                
                // spine 條目
                spineItems.AppendLine($"    <itemref idref=\"page{i}\"/>");
                
                // 導航條目
                navItems.AppendLine($"    <li><a href=\"{htmlName}\">Page {i + 1}</a></li>");
            }
            
            // 4. content.opf
            string contentOpf = $@"<?xml version=""1.0"" encoding=""UTF-8""?>
<package xmlns=""http://www.idpf.org/2007/opf"" version=""3.0"" unique-identifier=""bookid"">
  <metadata xmlns:dc=""http://purl.org/dc/elements/1.1/"">
    <dc:title>Image Collection</dc:title>
    <dc:creator>Unknown</dc:creator>
    <dc:language>en</dc:language>
    <dc:identifier id=""bookid"">urn:uuid:{Guid.NewGuid()}</dc:identifier>
    <meta property=""dcterms:modified"">{DateTime.UtcNow:yyyy-MM-ddTHH:mm:ssZ}</meta>
  </metadata>
  <manifest>
    <item id=""nav"" href=""nav.xhtml"" media-type=""application/xhtml+xml"" properties=""nav""/>
{manifestItems}  </manifest>
  <spine>
{spineItems}  </spine>
</package>";
            File.WriteAllText(Path.Combine(tempDir, "OEBPS", "content.opf"), contentOpf);
            
            // 5. nav.xhtml (EPUB 3 必須)
            string navXhtml = $@"<?xml version=""1.0"" encoding=""UTF-8""?>
<!DOCTYPE html>
<html xmlns=""http://www.w3.org/1999/xhtml"" xmlns:epub=""http://www.idpf.org/2007/ops"">
<head>
  <title>Table of Contents</title>
</head>
<body>
  <nav epub:type=""toc"">
    <h1>Table of Contents</h1>
    <ol>
{navItems}    </ol>
  </nav>
</body>
</html>";
            File.WriteAllText(Path.Combine(tempDir, "OEBPS", "nav.xhtml"), navXhtml);
            
            // 6. 打包成 EPUB (ZIP)
            if (File.Exists(outputEpub)) File.Delete(outputEpub);
            
            // mimetype 必須無壓縮且第一個
            using (var zip = ZipFile.Open(outputEpub, ZipArchiveMode.Create))
            {
                zip.CreateEntryFromFile(Path.Combine(tempDir, "mimetype"), "mimetype", CompressionLevel.NoCompression);
            }
            
            // 其他文件正常壓縮
            using (var zip = ZipFile.Open(outputEpub, ZipArchiveMode.Update))
            {
                AddDirectoryToZip(zip, Path.Combine(tempDir, "META-INF"), "META-INF");
                AddDirectoryToZip(zip, Path.Combine(tempDir, "OEBPS"), "OEBPS");
            }
            
            Console.WriteLine($"✅ EPUB 生成成功: {outputEpub}");
            Console.WriteLine($"📚 總頁數: {imageFiles.Length}");
        }
        finally
        {
            // 清理臨時文件
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, true);
        }
    }
    
    static void AddDirectoryToZip(ZipArchive zip, string sourceDir, string entryPrefix)
    {
        foreach (var file in Directory.GetFiles(sourceDir, "*", SearchOption.AllDirectories))
        {
            string relativePath = file.Substring(sourceDir.Length + 1).Replace('\\', '/');
            string entryName = entryPrefix + "/" + relativePath;
            zip.CreateEntryFromFile(file, entryName, CompressionLevel.Optimal);
        }
    }
}
