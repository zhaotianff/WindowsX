using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WindowsX.Shell.Util
{
    public class CompressHelper
    {
        public static byte[] Compress(byte[] data)
        {
            byte[] buffer;
            using (MemoryStream stream = new MemoryStream())
            {
                using (GZipStream stream2 = new GZipStream(stream, CompressionMode.Compress))
                {
                    stream2.Write(data, 0, data.Length);
                    stream2.Close();
                    buffer = stream.ToArray();
                }
            }
            return buffer;
        }

        public static byte[] Decompress( byte[] data)
        {
            byte[] buffer;
            using (MemoryStream stream = new MemoryStream(data))
            {
                using (GZipStream stream2 = new GZipStream(stream, CompressionMode.Decompress))
                {
                    using (MemoryStream stream3 = new MemoryStream())
                    {
                        stream2.CopyTo(stream3);
                        buffer = stream3.ToArray();
                    }
                }
            }
            return buffer;
        }
    }
}
