using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace CyberScrcpy
{
    // Minimal zero-dependency QR Code generator (Versions 1..4, Byte Mode, ECC Level L).
    // Supports payloads up to 78 UTF-8 bytes (more than enough for Android 11+ ADB QR pairing).
    public static class QrCodeGenerator
    {
        private static readonly int[] DataCodewords = { 0, 19, 34, 55, 80 };
        private static readonly int[] EccCodewords = { 0, 7, 10, 15, 20 };
        private static readonly int[] AlignmentPos = { 0, 0, 18, 22, 26 };

        private static readonly int[] GfExp = new int[512];
        private static readonly int[] GfLog = new int[256];

        static QrCodeGenerator()
        {
            int x = 1;
            for (int i = 0; i < 255; i++)
            {
                GfExp[i] = x;
                GfLog[x] = i;
                x <<= 1;
                if ((x & 0x100) != 0) x ^= 0x11D;
            }
            for (int i = 255; i < 512; i++) GfExp[i] = GfExp[i - 255];
        }

        private static int GfMul(int a, int b)
        {
            if (a == 0 || b == 0) return 0;
            return GfExp[GfLog[a] + GfLog[b]];
        }

        private static int[] ComputeRsEcc(byte[] data, int eccLen)
        {
            int[] gen = new int[eccLen + 1];
            gen[0] = 1;
            for (int i = 0; i < eccLen; i++)
            {
                int factor = GfExp[i];
                for (int j = i + 1; j >= 1; j--)
                {
                    gen[j] = gen[j] ^ GfMul(gen[j - 1], factor);
                }
            }

            int[] msg = new int[data.Length + eccLen];
            for (int i = 0; i < data.Length; i++) msg[i] = data[i];

            for (int i = 0; i < data.Length; i++)
            {
                int coef = msg[i];
                if (coef != 0)
                {
                    for (int j = 0; j < gen.Length; j++)
                    {
                        msg[i + j] ^= GfMul(gen[j], coef);
                    }
                }
            }

            int[] ecc = new int[eccLen];
            Array.Copy(msg, data.Length, ecc, 0, eccLen);
            return ecc;
        }

        public static bool[,] EncodeMatrix(string text)
        {
            byte[] payload = Encoding.UTF8.GetBytes(text ?? "");
            int version = 0;
            for (int v = 1; v <= 4; v++)
            {
                // Byte mode header: 4 bits mode + 8 bits length
                if (payload.Length + 2 <= DataCodewords[v])
                {
                    version = v;
                    break;
                }
            }
            if (version == 0) throw new ArgumentException("QR payload too long (max 78 bytes).");

            int dataCap = DataCodewords[version];
            int eccLen = EccCodewords[version];

            var bits = new List<bool>();
            AppendBits(bits, 0x4, 4); // Byte mode
            AppendBits(bits, payload.Length, 8);
            for (int i = 0; i < payload.Length; i++) AppendBits(bits, payload[i], 8);

            int maxBits = dataCap * 8;
            int term = Math.Min(4, maxBits - bits.Count);
            for (int i = 0; i < term; i++) bits.Add(false);
            while (bits.Count % 8 != 0) bits.Add(false);

            byte[] data = new byte[dataCap];
            int byteCount = bits.Count / 8;
            for (int i = 0; i < byteCount; i++)
            {
                int val = 0;
                for (int b = 0; b < 8; b++)
                {
                    if (bits[i * 8 + b]) val |= (1 << (7 - b));
                }
                data[i] = (byte)val;
            }
            bool alt = true;
            for (int i = byteCount; i < dataCap; i++)
            {
                data[i] = alt ? (byte)0xEC : (byte)0x11;
                alt = !alt;
            }

            int[] ecc = ComputeRsEcc(data, eccLen);
            byte[] full = new byte[dataCap + eccLen];
            Array.Copy(data, 0, full, 0, dataCap);
            for (int i = 0; i < eccLen; i++) full[dataCap + i] = (byte)ecc[i];

            int size = 17 + version * 4;
            bool[,] mod = new bool[size, size];
            bool[,] isFunc = new bool[size, size];

            PlaceFinder(mod, isFunc, 0, 0);
            PlaceFinder(mod, isFunc, size - 7, 0);
            PlaceFinder(mod, isFunc, 0, size - 7);

            // Separators
            for (int i = 0; i < 8; i++)
            {
                SetFunc(mod, isFunc, 7, i, false);
                SetFunc(mod, isFunc, i, 7, false);
                SetFunc(mod, isFunc, size - 8, i, false);
                SetFunc(mod, isFunc, size - 1 - i, 7, false);
                SetFunc(mod, isFunc, 7, size - 1 - i, false);
                SetFunc(mod, isFunc, i, size - 8, false);
            }

            // Timing patterns
            for (int i = 8; i < size - 8; i++)
            {
                bool dark = (i % 2 == 0);
                SetFunc(mod, isFunc, i, 6, dark);
                SetFunc(mod, isFunc, 6, i, dark);
            }

            // Alignment pattern (Versions 2..4)
            int ap = AlignmentPos[version];
            if (ap > 0)
            {
                for (int dy = -2; dy <= 2; dy++)
                {
                    for (int dx = -2; dx <= 2; dx++)
                    {
                        bool dark = Math.Max(Math.Abs(dx), Math.Abs(dy)) != 1;
                        SetFunc(mod, isFunc, ap + dx, ap + dy, dark);
                    }
                }
            }

            // Dark module & reserve format info
            SetFunc(mod, isFunc, 8, size - 8, true);
            ReserveFormat(isFunc, size);

            // Place data bits (zig-zag upward/downward)
            int bitIdx = 0;
            int totalBits = full.Length * 8;
            bool up = true;
            for (int right = size - 1; right >= 1; right -= 2)
            {
                if (right == 6) right = 5;
                for (int vert = 0; vert < size; vert++)
                {
                    int y = up ? (size - 1 - vert) : vert;
                    for (int j = 0; j < 2; j++)
                    {
                        int x = right - j;
                        if (isFunc[y, x]) continue;
                        bool dark = false;
                        if (bitIdx < totalBits)
                        {
                            dark = ((full[bitIdx >> 3] >> (7 - (bitIdx & 7))) & 1) != 0;
                            bitIdx++;
                        }
                        // Mask pattern 0: (x + y) % 2 == 0
                        if (((x + y) & 1) == 0) dark = !dark;
                        mod[y, x] = dark;
                    }
                }
                up = !up;
            }

            // Write format bits for ECC=L (01) + Mask=0 (000) -> 01000 -> BCH+mask = 0x77C4 (111011111000100)
            WriteFormatBits(mod, size, 0x77C4);
            return mod;
        }

        private static void AppendBits(List<bool> bits, int val, int count)
        {
            for (int i = count - 1; i >= 0; i--)
            {
                bits.Add(((val >> i) & 1) != 0);
            }
        }

        private static void SetFunc(bool[,] mod, bool[,] isFunc, int x, int y, bool dark)
        {
            if (x < 0 || y < 0 || x >= mod.GetLength(1) || y >= mod.GetLength(0)) return;
            mod[y, x] = dark;
            isFunc[y, x] = true;
        }

        private static void PlaceFinder(bool[,] mod, bool[,] isFunc, int x0, int y0)
        {
            for (int dy = 0; dy < 7; dy++)
            {
                for (int dx = 0; dx < 7; dx++)
                {
                    bool border = dx == 0 || dx == 6 || dy == 0 || dy == 6;
                    bool center = dx >= 2 && dx <= 4 && dy >= 2 && dy <= 4;
                    SetFunc(mod, isFunc, x0 + dx, y0 + dy, border || center);
                }
            }
        }

        private static void ReserveFormat(bool[,] isFunc, int size)
        {
            for (int i = 0; i < 9; i++)
            {
                isFunc[8, i] = true;
                isFunc[i, 8] = true;
            }
            for (int i = 0; i < 8; i++)
            {
                isFunc[8, size - 1 - i] = true;
                isFunc[size - 1 - i, 8] = true;
            }
        }

        private static void WriteFormatBits(bool[,] mod, int size, int fmt)
        {
            // Bit 14 (MSB) down to 0
            for (int i = 0; i <= 5; i++) mod[8, i] = ((fmt >> (14 - i)) & 1) != 0;
            mod[8, 7] = ((fmt >> 8) & 1) != 0;
            mod[8, 8] = ((fmt >> 7) & 1) != 0;
            mod[7, 8] = ((fmt >> 6) & 1) != 0;
            for (int i = 0; i <= 5; i++) mod[5 - i, 8] = ((fmt >> (5 - i)) & 1) != 0;

            for (int i = 0; i < 7; i++) mod[size - 1 - i, 8] = ((fmt >> (14 - i)) & 1) != 0;
            for (int i = 0; i < 8; i++) mod[8, size - 8 + i] = ((fmt >> (7 - i)) & 1) != 0;
        }

        public static BitmapSource RenderToBitmap(string text, int scale, int quietZone)
        {
            bool[,] matrix = EncodeMatrix(text);
            int n = matrix.GetLength(0);
            int total = (n + quietZone * 2) * scale;
            byte[] pixels = new byte[total * total * 4];
            for (int i = 0; i < pixels.Length; i += 4)
            {
                pixels[i] = 255;
                pixels[i + 1] = 255;
                pixels[i + 2] = 255;
                pixels[i + 3] = 255;
            }
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    if (!matrix[y, x]) continue;
                    int py0 = (y + quietZone) * scale;
                    int px0 = (x + quietZone) * scale;
                    for (int dy = 0; dy < scale; dy++)
                    {
                        int rowOffset = ((py0 + dy) * total) * 4;
                        for (int dx = 0; dx < scale; dx++)
                        {
                            int idx = rowOffset + (px0 + dx) * 4;
                            pixels[idx] = 8;
                            pixels[idx + 1] = 11;
                            pixels[idx + 2] = 18;
                            pixels[idx + 3] = 255;
                        }
                    }
                }
            }
            var bmp = new WriteableBitmap(total, total, 96, 96, PixelFormats.Bgra32, null);
            bmp.WritePixels(new Int32Rect(0, 0, total, total), pixels, total * 4, 0);
            bmp.Freeze();
            return bmp;
        }
    }
}
