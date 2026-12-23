namespace OpenMcdf.Ole.Tests;

[TestClass]
public class PropertySetStreamTests
{
    private const int BlobLength = 1000;

    [TestMethod]
    public void ReadSeparateValues()
    {
        using var cf = RootStorage.CreateInMemory();
        using CfbStream stream = CreateBlobPropertyStream(cf, 100, false);
        OlePropertiesContainer co = new(stream);

        Assert.AreEqual(100, co.Properties.Count(p => p.Value is byte[] { Length: BlobLength }));
    }

    // Two small properties with the same offset don't exceed the stream length, so they are still read
    [TestMethod]
    public void ReadSharedCodePageValue()
    {
        using var cf = RootStorage.CreateInMemory();
        using CfbStream stream = CreateBlobPropertyStream(cf, 1, true, 24);
        OlePropertiesContainer co = new(stream);

        Assert.AreEqual((short)1252, co.Properties[1].Value);
    }

    // Every property would get its own copy of the value
    [TestMethod]
    public void ShouldThrowWhenValuesExceedStreamLength()
    {
        using var cf = RootStorage.CreateInMemory();
        using CfbStream stream = CreateBlobPropertyStream(cf, 100, true);

        Assert.ThrowsExactly<FileFormatException>(() => new OlePropertiesContainer(stream));
    }

    // Create a stream with a code page and blob properties, which use the same value if shared is set
    private static CfbStream CreateBlobPropertyStream(RootStorage storage, int count, bool shared, uint? offset = null)
    {
        CfbStream stream = storage.CreateStream(PropertySetNames.SummaryInformation);
        using BinaryWriter writer = new(stream, System.Text.Encoding.UTF8, leaveOpen: true);

        // Property set stream header
        writer.Write((ushort)0xFFFE); // Byte order
        writer.Write((ushort)0); // Version
        writer.Write(0x00020006U); // System identifier
        writer.Write(Guid.Empty.ToByteArray()); // CLSID
        writer.Write(1U); // Number of property sets
        writer.Write(Guid.Parse("F29F85E0-4FF9-1068-AB91-08002B27B3D9").ToByteArray()); // FMTID_SummaryInformation
        writer.Write(48U); // Offset of the property set

        // Property set header, followed by the identifiers and offsets
        uint codePageOffset = 8 + 8 * ((uint)count + 1);
        writer.Write(0U); // Size
        writer.Write((uint)count + 1); // Number of properties
        writer.Write(1U); // CodePage
        writer.Write(codePageOffset);
        for (uint i = 0; i < count; i++)
        {
            writer.Write(100 + i);
            writer.Write(offset ?? codePageOffset + 8 + (shared ? 0 : i * (8 + BlobLength)));
        }

        writer.Write((uint)VTPropertyType.VT_I2);
        writer.Write(1252);

        for (int i = 0; i < (shared ? 1 : count); i++)
        {
            writer.Write((uint)VTPropertyType.VT_BLOB);
            writer.Write(BlobLength);
            writer.Write(new byte[BlobLength]);
        }

        return stream;
    }
}
