using SkiaSharp;

sealed record ImagePayload(byte[] Bytes, SKEncodedImageFormat Format)
{
    public static ImagePayload Read(ImageEntry entry)
    {
        using var input = entry.Open();
        // Inspect the header before passing any data to the native image decoder.
        Span<byte> header = stackalloc byte[2];
        int headerLength = input.ReadAtLeast(header, 2, throwOnEndOfStream: false);
        if (headerLength == 2 && header[0] == 0x4D && header[1] == 0x5A)
            throw new InvalidDataException("偵測到 MZ 檔頭（疑似 Windows EXE/DLL 偽裝成圖片），拒絕讀取");

        using var buffer = new MemoryStream();
        buffer.Write(header[..headerLength]);
        input.CopyTo(buffer);
        byte[] bytes = buffer.ToArray();
        using var data = SKData.CreateCopy(bytes);
        using var codec = SKCodec.Create(data)
            ?? throw new InvalidDataException("無法辨識圖片格式或圖片已損毀");
        return new ImagePayload(bytes, codec.EncodedFormat);
    }

    public byte[] ToPng()
    {
        // For animated images, use the first frame as a single page.
        using var bitmap = SKBitmap.Decode(Bytes)
            ?? throw new InvalidDataException("圖片解碼失敗");
        using var image = SKImage.FromBitmap(bitmap);
        using var png = image.Encode(SKEncodedImageFormat.Png, 100)
            ?? throw new InvalidDataException("PNG 編碼失敗");
        return png.ToArray();
    }

    public (byte[] Bytes, string Extension, string MediaType) ForEpub() => Format switch
    {
        SKEncodedImageFormat.Jpeg => (Bytes, ".jpg", "image/jpeg"),
        SKEncodedImageFormat.Png => (Bytes, ".png", "image/png"),
        SKEncodedImageFormat.Gif => (Bytes, ".gif", "image/gif"),
        _ => (ToPng(), ".png", "image/png")
    };
}
