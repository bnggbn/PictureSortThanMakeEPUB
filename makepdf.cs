using System;
using System.IO;
using System.Linq;
using PdfSharp.Pdf;
using PdfSharp.Drawing;
using System.Text.RegularExpressions;
//using iText.Kernel.Pdf;

class Program_makePDF
{
    public void work()
    {
        string inputFolder = @"D:\dl\makepdf\src";  // 修改成你的圖片資料夾
        string outputPdf = @"D:\dl\makepdf\output\book.pdf"; // PDF 輸出路徑

        // 讀取資料夾內的所有圖片
        string[] supportedExtensions = { ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp" };
        string[] imageFiles = Directory.GetFiles(inputFolder)
            .Where(f => supportedExtensions.Contains(Path.GetExtension(f).ToLower()))
            .OrderBy(f => Regex.Match(Path.GetFileNameWithoutExtension(f), @"\d").Value) // 依據檔名數字排序
            .ToArray();

        if (imageFiles.Length == 0)
        {
            Console.WriteLine("資料夾內沒有找到圖片");
            return;
        }

        // 創建 PDF 文件
        PdfDocument pdfDocument = new PdfDocument();
        pdfDocument.Info.Title = "圖片電子書";

        // 為每一張圖片創建一頁
        foreach (string imagePath in imageFiles)
        {
            // 創建新的一頁
            PdfPage pdfPage = pdfDocument.AddPage();
            XGraphics gfx = XGraphics.FromPdfPage(pdfPage);

            // 載入圖片
            XImage image = XImage.FromFile(imagePath);

            // 計算圖片的縮放比例，將圖片完全填滿頁面
            double width = pdfPage.Width;
            double height = pdfPage.Height;
            double scaleX = width / image.PixelWidth;
            double scaleY = height / image.PixelHeight;
            double scale = Math.Min(scaleX, scaleY);

            // 計算圖片的起始位置，使其居中
            double x = (width - image.PixelWidth * scale) / 2;
            double y = (height - image.PixelHeight * scale) / 2;

            // 在頁面上畫出圖片
            gfx.DrawImage(image, x, y, image.PixelWidth * scale, image.PixelHeight * scale);
        }

        // 保存為 PDF 文件
        pdfDocument.Save(outputPdf);
        Console.WriteLine($"PDF 生成成功: {outputPdf}");
    }
}
