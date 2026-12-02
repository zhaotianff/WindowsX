using Microsoft.VisualStudio.TestTools.UnitTesting;
using WindowsX.Shell.Util;

namespace WindowsX.ShellTests;

[TestClass]
public class CompressTests
{
    [TestMethod]
    public void TestMethod1()
    {
        var buffer = System.IO.File.ReadAllBytes(Environment.GetFolderPath(Environment.SpecialFolder.Desktop) + "\\TV.jpg");
        var compressedBuffer = CompressHelper.Compress(buffer);
        System.IO.File.WriteAllBytes(Environment.GetFolderPath(Environment.SpecialFolder.Desktop) + "\\TV.bin", compressedBuffer);
        var decompressedBuffer = CompressHelper.Decompress(compressedBuffer);
        Assert.IsTrue(buffer.Length > compressedBuffer.Length);
        Assert.IsTrue(buffer.Length == decompressedBuffer.Length);
    }
}
