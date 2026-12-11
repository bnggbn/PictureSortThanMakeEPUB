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
