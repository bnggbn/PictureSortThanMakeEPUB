# PictureSortThanMakeEPUB

將圖片資料夾、ZIP 或 CBZ 按檔名自然排序，轉成 PDF 或 EPUB。

## 快速開始

下載並解壓 [Windows x64 版](https://github.com/bnggbn/PictureSortThanMakeEPUB/releases/latest/download/PictureSortThanMakeEPUB-win-x64.zip)。免安裝 .NET，在解壓後的資料夾開啟 PowerShell 執行。

```powershell
# 單檔轉 PDF，輸出到原檔旁
.\PictureSortThanMakeEPUB.exe "D:\漫畫\第1集.zip"

# 遞迴將資料夾內的 ZIP 和 CBZ 轉成 PDF
.\PictureSortThanMakeEPUB.exe -r "D:\漫畫"

# 指定輸出為 EPUB
.\PictureSortThanMakeEPUB.exe "D:\漫畫\第1集.zip" "D:\漫畫\第1集.epub"
```

無參數時會把目前資料夾的圖片轉成 `book.pdf`。只傳 `-r` 時會從目前資料夾掃描。批次模式會略過已有的 PDF，加上 `--overwrite` 可重新產生。

## 圖片格式

支援 JPG、JPEG、PNG、GIF、BMP、WebP。辨識實際圖片格式；PDF 優先使用原始 JPEG、PNG、BMP，必要時轉為 PNG，動畫使用第一幀。EPUB 保留原始 JPEG、PNG、GIF，BMP 和 WebP 轉為 PNG 以改善閱讀器相容性。若轉換失敗會顯示圖片名稱。

開發使用 .NET 8；Windows x64 單檔發行版包含 SkiaSharp 原生解碼器，執行時不需要另外安裝 .NET。Linux 若需自行建置，請另行提供相容的 SkiaSharp Linux native assets。

讀取圖片時若偵測到 MZ 檔頭（疑似 Windows EXE/DLL 偽裝成圖片），會在圖片解碼前拒絕處理，並顯示來源檔名。批次模式會繼續處理其他壓縮檔。此檢查不等同於完整防毒掃描。

錯誤訊息也包含自然排序後的圖片序號及總張數（例如 `第 7/8 張，7.jpg`）；壓縮檔中的圖片名稱會保留內部相對路徑。序號從 1 開始，僅計算支援的圖片副檔名。
