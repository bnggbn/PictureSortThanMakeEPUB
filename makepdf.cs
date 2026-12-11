using PdfSharp.Pdf;
using PdfSharp.Drawing;
using SkiaSharp;

class Program_makePDF
{
    public void work(ImageEntry[] images, string outputPdf)
    {
        using var pdfDocument = new PdfDocument();
        pdfDocument.Info.Title = "圖片電子書";

        for (int i = 0; i < images.Length; i++)
        {
            ImageEntry entry = images[i];
            try
            {
                var payload = ImagePayload.Read(entry);
                bool nativeFormat = payload.Format is SKEncodedImageFormat.Jpeg
                    or SKEncodedImageFormat.Png or SKEncodedImageFormat.Bmp;
                byte[] bytes = nativeFormat ? payload.Bytes : payload.ToPng();

                // PDFsharp 6.1 needs an accessible MemoryStream buffer.
                using var stream = new MemoryStream(bytes, 0, bytes.Length, false, true);
                using var fallback = new MemoryStream();
                XImage decoded;
                try
                {
                    decoded = XImage.FromStream(stream);
                }
                catch (Exception ex) when (nativeFormat &&
                    ex is ArgumentException or InvalidOperationException or NotSupportedException)
                {
                    // Some JPEG/PNG/BMP variants are not supported by PDFsharp.
                    byte[] png = payload.ToPng();
                    fallback.Write(png);
                    fallback.Position = 0;
                    decoded = XImage.FromStream(fallback);
                }

                using XImage image = decoded;
                PdfPage page = pdfDocument.AddPage();
                using XGraphics gfx = XGraphics.FromPdfPage(page);
                double width = page.Width.Point;
                double height = page.Height.Point;
                double scale = Math.Min(width / image.PixelWidth, height / image.PixelHeight);
                double x = (width - image.PixelWidth * scale) / 2;
                double y = (height - image.PixelHeight * scale) / 2;
                gfx.DrawImage(image, x, y, image.PixelWidth * scale, image.PixelHeight * scale);
            }
            catch (Exception ex)
            {
                throw new InvalidDataException($"圖片轉換失敗（第 {i + 1}/{images.Length} 張，{entry.Name}）: {ex.Message}", ex);
            }
        }

        pdfDocument.Save(outputPdf);
    }
}
