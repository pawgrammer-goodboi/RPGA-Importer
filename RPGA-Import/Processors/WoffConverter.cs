using System.IO.Compression;
using System.Text;

namespace RPGA_Import.Processors;

/// <summary>
/// Converts WOFF (Web Open Font Format) files to TTF/OTF format.
/// WOFF is a compressed container format that wraps the original font data.
/// </summary>
public static class WoffConverter
{
    // WOFF1 signature
    private static readonly byte[] WoffSignature = { 0x77, 0x4F, 0x46, 0x46 }; // 'wOFF'

    // OpenType table tag for 'name' table
    private const uint NameTableTag = 0x6E616D65; // 'name' in big-endian

    /// <summary>
    /// Extracts the font family name from a WOFF file.
    /// </summary>
    /// <param name="woffPath">Path to the WOFF file</param>
    /// <returns>The font family name, or null if not found</returns>
    public static string? GetFontFamilyName(string woffPath)
    {
        using var stream = File.OpenRead(woffPath);
        return GetFontFamilyName(stream);
    }

    /// <summary>
    /// Extracts the font family name from a WOFF stream.
    /// </summary>
    /// <param name="woffStream">Input WOFF stream</param>
    /// <returns>The font family name, or null if not found</returns>
    public static string? GetFontFamilyName(Stream woffStream)
    {
        using var reader = new BinaryReader(woffStream, Encoding.UTF8, leaveOpen: true);

        // Read WOFF header
        var header = ReadWoffHeader(reader);

        // Find the 'name' table
        for (int i = 0; i < header.NumTables; i++)
        {
            var entry = ReadTableEntry(reader);

            if (entry.Tag == NameTableTag)
            {
                // Found the name table - read and decompress it
                woffStream.Seek(entry.Offset, SeekOrigin.Begin);
                var compressedData = reader.ReadBytes((int)entry.CompLength);

                byte[] nameTableData;
                if (entry.CompLength == entry.OrigLength)
                {
                    nameTableData = compressedData;
                }
                else
                {
                    nameTableData = DecompressZlib(compressedData, (int)entry.OrigLength);
                }

                return ParseNameTable(nameTableData);
            }
        }

        return null;
    }

    /// <summary>
    /// Parses the OpenType 'name' table to extract the font family name.
    /// </summary>
    private static string? ParseNameTable(byte[] nameTableData)
    {
        if (nameTableData.Length < 6)
            return null;

        using var stream = new MemoryStream(nameTableData);
        using var reader = new BinaryReader(stream);

        // Name table header
        ushort format = SwapEndian(reader.ReadUInt16());
        ushort count = SwapEndian(reader.ReadUInt16());
        ushort stringOffset = SwapEndian(reader.ReadUInt16());

        // Look for name ID 1 (Font Family) or 4 (Full Name)
        // Prefer platform 3 (Windows), encoding 1 (Unicode BMP)
        string? familyName = null;
        string? fallbackName = null;

        for (int i = 0; i < count; i++)
        {
            if (stream.Position + 12 > nameTableData.Length)
                break;

            ushort platformId = SwapEndian(reader.ReadUInt16());
            ushort encodingId = SwapEndian(reader.ReadUInt16());
            ushort languageId = SwapEndian(reader.ReadUInt16());
            ushort nameId = SwapEndian(reader.ReadUInt16());
            ushort length = SwapEndian(reader.ReadUInt16());
            ushort offset = SwapEndian(reader.ReadUInt16());

            // Name ID 1 = Font Family name
            if (nameId == 1)
            {
                int stringStart = stringOffset + offset;
                if (stringStart + length <= nameTableData.Length)
                {
                    string name = DecodeNameString(nameTableData, stringStart, length, platformId, encodingId);

                    // Prefer Windows Unicode (platform 3, encoding 1)
                    if (platformId == 3 && encodingId == 1)
                    {
                        familyName = name;
                    }
                    else if (fallbackName == null)
                    {
                        fallbackName = name;
                    }
                }
            }
        }

        return familyName ?? fallbackName;
    }

    /// <summary>
    /// Decodes a name string based on platform and encoding.
    /// </summary>
    private static string DecodeNameString(byte[] data, int offset, int length, ushort platformId, ushort encodingId)
    {
        // Platform 3 (Windows) with encoding 1 (Unicode BMP) uses UTF-16 BE
        if (platformId == 3 && encodingId == 1)
        {
            return Encoding.BigEndianUnicode.GetString(data, offset, length);
        }

        // Platform 1 (Macintosh) typically uses MacRoman, but ASCII subset works for most font names
        // Platform 0 (Unicode) also uses UTF-16 BE
        if (platformId == 0)
        {
            return Encoding.BigEndianUnicode.GetString(data, offset, length);
        }

        // Fallback to ASCII for other platforms
        return Encoding.ASCII.GetString(data, offset, length);
    }

    /// <summary>
    /// Converts a WOFF font stream to TTF/OTF format.
    /// </summary>
    /// <param name="woffStream">Input WOFF stream</param>
    /// <param name="outputStream">Output TTF/OTF stream</param>
    public static void ConvertToTtf(Stream woffStream, Stream outputStream)
    {
        using var reader = new BinaryReader(woffStream);
        using var writer = new BinaryWriter(outputStream);

        // Read WOFF header
        var header = ReadWoffHeader(reader);

        // Write SFNT header (TTF/OTF format)
        WriteSfntHeader(writer, header);

        // Read table directory entries
        var tableEntries = new List<WoffTableEntry>();
        for (int i = 0; i < header.NumTables; i++)
        {
            tableEntries.Add(ReadTableEntry(reader));
        }

        // Calculate table offsets in output file
        // SFNT header is 12 bytes, each table record is 16 bytes
        int tableDataOffset = 12 + (header.NumTables * 16);

        // Align to 4-byte boundary
        tableDataOffset = (tableDataOffset + 3) & ~3;

        // Write table directory and decompress table data
        var tableData = new List<(WoffTableEntry entry, byte[] data)>();

        foreach (var entry in tableEntries)
        {
            // Read and decompress table data
            woffStream.Seek(entry.Offset, SeekOrigin.Begin);
            var compressedData = reader.ReadBytes((int)entry.CompLength);

            byte[] decompressedData;
            if (entry.CompLength == entry.OrigLength)
            {
                // Not compressed
                decompressedData = compressedData;
            }
            else
            {
                // Decompress using zlib (deflate with 2-byte header)
                decompressedData = DecompressZlib(compressedData, (int)entry.OrigLength);
            }

            tableData.Add((entry, decompressedData));
        }

        // Sort tables by tag for proper TTF ordering
        tableData.Sort((a, b) => a.entry.Tag.CompareTo(b.entry.Tag));

        // Write table directory
        int currentOffset = tableDataOffset;
        foreach (var (entry, data) in tableData)
        {
            // Write table record: tag, checksum, offset, length
            writer.Write(SwapEndian(entry.Tag));
            writer.Write(SwapEndian(entry.OrigChecksum));
            writer.Write(SwapEndian((uint)currentOffset));
            writer.Write(SwapEndian(entry.OrigLength));

            // Calculate next offset (aligned to 4 bytes)
            currentOffset += data.Length;
            currentOffset = (currentOffset + 3) & ~3;
        }

        // Pad to table data offset
        int padding = tableDataOffset - (int)outputStream.Position;
        if (padding > 0)
        {
            writer.Write(new byte[padding]);
        }

        // Write table data
        foreach (var (entry, data) in tableData)
        {
            writer.Write(data);

            // Pad to 4-byte boundary
            int tablePadding = ((data.Length + 3) & ~3) - data.Length;
            if (tablePadding > 0)
            {
                writer.Write(new byte[tablePadding]);
            }
        }
    }

    private static WoffHeader ReadWoffHeader(BinaryReader reader)
    {
        var signature = reader.ReadBytes(4);
        if (!signature.SequenceEqual(WoffSignature))
        {
            throw new InvalidDataException("Invalid WOFF signature");
        }

        return new WoffHeader
        {
            Flavor = SwapEndian(reader.ReadUInt32()),
            Length = SwapEndian(reader.ReadUInt32()),
            NumTables = SwapEndian(reader.ReadUInt16()),
            Reserved = SwapEndian(reader.ReadUInt16()),
            TotalSfntSize = SwapEndian(reader.ReadUInt32()),
            MajorVersion = SwapEndian(reader.ReadUInt16()),
            MinorVersion = SwapEndian(reader.ReadUInt16()),
            MetaOffset = SwapEndian(reader.ReadUInt32()),
            MetaLength = SwapEndian(reader.ReadUInt32()),
            MetaOrigLength = SwapEndian(reader.ReadUInt32()),
            PrivOffset = SwapEndian(reader.ReadUInt32()),
            PrivLength = SwapEndian(reader.ReadUInt32())
        };
    }

    private static WoffTableEntry ReadTableEntry(BinaryReader reader)
    {
        return new WoffTableEntry
        {
            Tag = SwapEndian(reader.ReadUInt32()),
            Offset = SwapEndian(reader.ReadUInt32()),
            CompLength = SwapEndian(reader.ReadUInt32()),
            OrigLength = SwapEndian(reader.ReadUInt32()),
            OrigChecksum = SwapEndian(reader.ReadUInt32())
        };
    }

    private static void WriteSfntHeader(BinaryWriter writer, WoffHeader header)
    {
        // Calculate search range, entry selector, range shift
        int numTables = header.NumTables;
        int searchRange = 1;
        int entrySelector = 0;
        while (searchRange * 2 <= numTables)
        {
            searchRange *= 2;
            entrySelector++;
        }
        searchRange *= 16;
        int rangeShift = (numTables * 16) - searchRange;

        // Write SFNT header
        writer.Write(SwapEndian(header.Flavor));
        writer.Write(SwapEndian((ushort)numTables));
        writer.Write(SwapEndian((ushort)searchRange));
        writer.Write(SwapEndian((ushort)entrySelector));
        writer.Write(SwapEndian((ushort)rangeShift));
    }

    private static byte[] DecompressZlib(byte[] compressedData, int originalLength)
    {
        // Skip zlib header (2 bytes) and decompress
        using var inputStream = new MemoryStream(compressedData, 2, compressedData.Length - 2);
        using var deflateStream = new DeflateStream(inputStream, CompressionMode.Decompress);
        using var outputStream = new MemoryStream(originalLength);

        deflateStream.CopyTo(outputStream);
        return outputStream.ToArray();
    }

    private static uint SwapEndian(uint value)
    {
        return ((value & 0x000000FF) << 24) |
               ((value & 0x0000FF00) << 8) |
               ((value & 0x00FF0000) >> 8) |
               ((value & 0xFF000000) >> 24);
    }

    private static ushort SwapEndian(ushort value)
    {
        return (ushort)(((value & 0x00FF) << 8) | ((value & 0xFF00) >> 8));
    }

    private struct WoffHeader
    {
        public uint Flavor;
        public uint Length;
        public ushort NumTables;
        public ushort Reserved;
        public uint TotalSfntSize;
        public ushort MajorVersion;
        public ushort MinorVersion;
        public uint MetaOffset;
        public uint MetaLength;
        public uint MetaOrigLength;
        public uint PrivOffset;
        public uint PrivLength;
    }

    private struct WoffTableEntry
    {
        public uint Tag;
        public uint Offset;
        public uint CompLength;
        public uint OrigLength;
        public uint OrigChecksum;
    }
}
