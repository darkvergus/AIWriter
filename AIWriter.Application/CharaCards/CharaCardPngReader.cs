using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;
using System.Text.Json;

namespace AIWriter.Application.CharaCards;

public static class CharaCardPngReader
{
    private static readonly byte[] PngSignature =
    [
        137,
        80,
        78,
        71,
        13,
        10,
        26,
        10
    ];

    public static async Task<string?> ReadEmbeddedJsonAsync(Stream pngStream, CancellationToken cancellationToken = default)
    {
        byte[] signatureBuffer = new byte[8];
        await pngStream.ReadExactlyAsync(signatureBuffer, cancellationToken);

        if (!signatureBuffer.SequenceEqual(PngSignature))
        {
            return null;
        }

        while (true)
        {
            byte[] lengthBuffer = new byte[4];
            int lengthReadCount = await pngStream.ReadAsync(lengthBuffer, cancellationToken);

            if (lengthReadCount == 0)
            {
                return null;
            }

            if (lengthReadCount != 4)
            {
                return null;
            }

            int chunkLength = BinaryPrimitives.ReadInt32BigEndian(lengthBuffer);

            if (chunkLength < 0)
            {
                return null;
            }

            byte[] chunkTypeBuffer = new byte[4];
            await pngStream.ReadExactlyAsync(chunkTypeBuffer, cancellationToken);
            string chunkType = Encoding.ASCII.GetString(chunkTypeBuffer);

            byte[] chunkData = new byte[chunkLength];
            await pngStream.ReadExactlyAsync(chunkData, cancellationToken);

            byte[] chunkCrcBuffer = new byte[4];
            await pngStream.ReadExactlyAsync(chunkCrcBuffer, cancellationToken);

            string? embeddedText = chunkType switch
            {
                "tEXt" => ReadTextChunk(chunkData),
                "iTXt" => ReadInternationalTextChunk(chunkData),
                "zTXt" => ReadCompressedTextChunk(chunkData),
                _ => null
            };

            if (!string.IsNullOrWhiteSpace(embeddedText))
            {
                string? embeddedJson = TryDecodeJson(embeddedText);

                if (!string.IsNullOrWhiteSpace(embeddedJson))
                {
                    return embeddedJson;
                }
            }

            if (chunkType == "IEND")
            {
                return null;
            }
        }
    }

    private static string? ReadTextChunk(byte[] chunkData)
    {
        int separatorIndex = Array.IndexOf(chunkData, (byte)0);

        if (separatorIndex <= 0)
        {
            return null;
        }

        string keyword = Encoding.Latin1.GetString(chunkData, 0, separatorIndex);

        return !keyword.Equals("chara", StringComparison.OrdinalIgnoreCase) ? null : Encoding.Latin1.GetString(chunkData, separatorIndex + 1, chunkData.Length - separatorIndex - 1);
    }

    private static string? ReadCompressedTextChunk(byte[] chunkData)
    {
        int separatorIndex = Array.IndexOf(chunkData, (byte)0);

        if (separatorIndex <= 0 || separatorIndex + 2 > chunkData.Length)
        {
            return null;
        }

        string keyword = Encoding.Latin1.GetString(chunkData, 0, separatorIndex);

        if (!keyword.Equals("chara", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        byte compressionMethod = chunkData[separatorIndex + 1];

        if (compressionMethod != 0)
        {
            return null;
        }

        byte[] compressedTextBytes = chunkData[(separatorIndex + 2)..];

        return DecompressZlibText(compressedTextBytes);
    }

    private static string? ReadInternationalTextChunk(byte[] chunkData)
    {
        int keywordSeparatorIndex = Array.IndexOf(chunkData, (byte)0);

        if (keywordSeparatorIndex <= 0 || keywordSeparatorIndex + 3 > chunkData.Length)
        {
            return null;
        }

        string keyword = Encoding.UTF8.GetString(chunkData, 0, keywordSeparatorIndex);

        if (!keyword.Equals("chara", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        byte compressionFlag = chunkData[keywordSeparatorIndex + 1];
        byte compressionMethod = chunkData[keywordSeparatorIndex + 2];

        int languageTagStartIndex = keywordSeparatorIndex + 3;
        int languageTagSeparatorIndex = Array.IndexOf(chunkData, (byte)0, languageTagStartIndex);

        if (languageTagSeparatorIndex < 0)
        {
            return null;
        }

        int translatedKeywordStartIndex = languageTagSeparatorIndex + 1;
        int translatedKeywordSeparatorIndex = Array.IndexOf(chunkData, (byte)0, translatedKeywordStartIndex);

        if (translatedKeywordSeparatorIndex < 0)
        {
            return null;
        }

        byte[] textBytes = chunkData[(translatedKeywordSeparatorIndex + 1)..];

        if (compressionFlag == 1)
        {
            return compressionMethod != 0 ? null : DecompressZlibText(textBytes);
        }

        return Encoding.UTF8.GetString(textBytes);
    }

    private static string? DecompressZlibText(byte[] compressedTextBytes)
    {
        try
        {
            using MemoryStream compressedTextStream = new(compressedTextBytes);
            using ZLibStream zlibStream = new(compressedTextStream, CompressionMode.Decompress);
            using MemoryStream decompressedTextStream = new();

            zlibStream.CopyTo(decompressedTextStream);

            return Encoding.UTF8.GetString(decompressedTextStream.ToArray());
        }
        catch
        {
            return null;
        }
    }

    private static string? TryDecodeJson(string embeddedText)
    {
        string trimmedEmbeddedText = embeddedText.Trim();

        if (string.IsNullOrWhiteSpace(trimmedEmbeddedText))
        {
            return null;
        }

        string? decodedBase64Json = TryDecodeBase64Json(trimmedEmbeddedText);

        if (!string.IsNullOrWhiteSpace(decodedBase64Json))
        {
            return decodedBase64Json;
        }

        return IsJson(trimmedEmbeddedText) ? trimmedEmbeddedText : null;
    }

    private static string? TryDecodeBase64Json(string embeddedText)
    {
        try
        {
            byte[] decodedBytes = Convert.FromBase64String(embeddedText);
            string decodedText = Encoding.UTF8.GetString(decodedBytes);

            return IsJson(decodedText) ? decodedText : null;
        }
        catch
        {
            return null;
        }
    }

    private static bool IsJson(string text)
    {
        try
        {
            using JsonDocument jsonDocument = JsonDocument.Parse(text);

            return jsonDocument.RootElement.ValueKind is JsonValueKind.Object or JsonValueKind.Array;
        }
        catch
        {
            return false;
        }
    }
}