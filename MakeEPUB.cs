//using System;
//using System.IO;
//using System.Linq;
//using System.Collections.Generic;
//using VersOne.Epub;

//namespace PictureSortThanMakeEPUB
//{


//    class Program
//    {
//        static void Main()
//        {
//            string inputFolder = @"C:\Your\Image\Folder";  // 修改成你的圖片資料夾
//            string outputEpub = @"C:\Your\Output\book.epub"; // EPUB 輸出路徑

//            // 讀取資料夾內的所有圖片
//            string[] supportedExtensions = { ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp" };
//            List<string> imageFiles = Directory.GetFiles(inputFolder)
//                .Where(f => supportedExtensions.Contains(Path.GetExtension(f).ToLower()))
//                .OrderBy(f => int.Parse(Path.GetFileNameWithoutExtension(f))) // 依據檔名數字排序
//                .ToList();

//            if (imageFiles.Count == 0)
//            {
//                Console.WriteLine("沒有找到圖片，請確認資料夾內有符合的圖片");
//                return;
//            }

//            // 創建 EPUB 書籍
//            EpubBook epubBook = new EpubBook
//            {
//                Title = "圖片電子書",
//                Author = "自動生成",
//                CoverImage = File.ReadAllBytes(imageFiles[0]) // 使用第一張圖作為封面
//            };

//            // 添加每一頁
//            for (int i = 0; i < imageFiles.Count; i++)
//            {
//                string imgPath = imageFiles[i];
//                string htmlContent = $"<html><body><img src=\"page{i + 1}.jpg\" style=\"max-width:100%;\" /></body></html>";

//                // 把圖片與 HTML 添加進 EPUB
//                epubBook.Resources.Add(new EpubTextContentFile($"page{i + 1}.html", htmlContent, EpubContentType.XHTML_1_1));
//                epubBook.Resources.Add(new EpubByteContentFile($"page{i + 1}.jpg", File.ReadAllBytes(imgPath), EpubContentType.IMAGE_JPEG));

//                // 添加導航目錄 (TOC)
//                epubBook.ReadingOrder.Add($"page{i + 1}.html");
//            }

//            // 輸出 EPUB
//            EpubWriter.Write(outputEpub, epubBook);
//            Console.WriteLine($"EPUB 生成成功: {outputEpub}");
//        }
//    }
//}