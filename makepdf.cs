using System;
using System.IO;
using System.Linq;
using PdfSharp.Pdf;
using PdfSharp.Drawing;
using System.Text.RegularExpressions;
//using iText.Kernel.Pdf;

class Program_makePDF
{
    public void work(ImageEntry[] images, string outputPdf)
    {
        // 創建 PDF 文件
        using PdfDocument pdfDocument = new PdfDocument();
        pdfDocument.Info.Title = "圖片電子書";

        // 為每一張圖片創建一頁
        foreach (ImageEntry entry in images)
        {
            // 創建新的一頁
            PdfPage pdfPage = pdfDocument.AddPage();
            using XGraphics gfx = XGraphics.FromPdfPage(pdfPage);

            // 載入圖片
            using Stream input = entry.Open();
            using var buffer = new MemoryStream();
            Stream imageStream = input;
            if (!input.CanSeek)
            {
                input.CopyTo(buffer);
                buffer.Position = 0;
                imageStream = buffer;
            }
            using XImage image = XImage.FromStream(imageStream);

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
    }
}
