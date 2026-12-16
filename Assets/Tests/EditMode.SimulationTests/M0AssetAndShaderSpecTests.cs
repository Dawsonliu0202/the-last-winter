using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using NUnit.Framework;

namespace ConcreteWinter.Tests.EditMode
{
    [TestFixture]
    public sealed class M0AssetAndShaderSpecTests
    {
        [Test]
        public void SpritesAndTextures_MatchStrictPixelGridDimensionsHardAlphaAndUnityMeta()
        {
            string artDir = WorkspacePaths.ArtRootDir;

            var spriteChecks = new (string File, int W, int H)[]
            {
                ("Sprites/spr_protagonist_front.png", 64, 64),
                ("Sprites/spr_protagonist_back.png", 64, 64),
                ("Sprites/spr_protagonist_side.png", 64, 64),
                ("Sprites/spr_passerby_front.png", 64, 64),
                ("Sprites/spr_barrel_stove.png", 36, 42),
                ("Sprites/spr_tree_stump.png", 32, 32),
                ("Sprites/spr_cardboard_stack.png", 32, 32)
            };

            foreach (var (rel, expectedW, expectedH) in spriteChecks)
            {
                string pngPath = Path.Combine(artDir, rel);
                Assert.That(File.Exists(pngPath), Is.True, $"Missing sprite: {rel}");

                var png = DecodePngRgba(pngPath);
                Assert.That(png.Width, Is.EqualTo(expectedW), $"{rel} width");
                Assert.That(png.Height, Is.EqualTo(expectedH), $"{rel} height");

                for (int i = 3; i < png.Rgba.Length; i += 4)
                {
                    byte a = png.Rgba[i];
                    Assert.That(a == 0 || a == 255, Is.True, $"{rel} has semi-transparent pixel alpha={a}");
                }

                AssertMetaSettings(pngPath + ".meta", isSprite: true);
            }

            var protBounds = MeasureOpaqueBounds(DecodePngRgba(Path.Combine(artDir, "Sprites/spr_protagonist_front.png")));
            var passBounds = MeasureOpaqueBounds(DecodePngRgba(Path.Combine(artDir, "Sprites/spr_passerby_front.png")));
            Assert.That(protBounds.Height, Is.EqualTo(61), "Protagonist height must be 61px (~192cm @ 32px/m)");
            Assert.That(passBounds.Height, Is.EqualTo(54), "Passerby height must be 54px (~172cm @ 32px/m)");
            Assert.That(passBounds.Width, Is.EqualTo(16), "Passerby shoulder width must be 16px");
            Assert.That(protBounds.Width, Is.GreaterThanOrEqualTo(26), "Protagonist silhouette must be >= 26px wide");

            foreach (string texRel in new[] { "Textures/tex_asphalt_32ppm.png", "Textures/tex_concrete_32ppm.png" })
            {
                string texPath = Path.Combine(artDir, texRel);
                Assert.That(File.Exists(texPath), Is.True, $"Missing texture: {texRel}");
                var tex = DecodePngRgba(texPath);
                Assert.That(tex.Width, Is.EqualTo(64));
                Assert.That(tex.Height, Is.EqualTo(64));
                AssertMetaSettings(texPath + ".meta", isSprite: false);
            }
        }

        [Test]
        public void UrpShaders_ContainRequiredPassesAndGlobalWeatherUniforms()
        {
            string shadersDir = Path.Combine(WorkspacePaths.ArtRootDir, "Shaders");

            string billboard = File.ReadAllText(Path.Combine(shadersDir, "LitPixelBillboard.shader"));
            Assert.That(billboard, Does.Contain("\"LightMode\" = \"UniversalForward\""));
            Assert.That(billboard, Does.Contain("\"LightMode\" = \"ShadowCaster\""));
            Assert.That(billboard, Does.Contain("_FORWARD_PLUS"));
            Assert.That(billboard, Does.Contain("clip("));

            string ground = File.ReadAllText(Path.Combine(shadersDir, "SnowWetGround.shader"));
            Assert.That(ground, Does.Contain("_GlobalWetness"));
            Assert.That(ground, Does.Contain("_GlobalSnowAmount"));
            Assert.That(ground, Does.Contain("_FORWARD_PLUS"));

            string dither = File.ReadAllText(Path.Combine(shadersDir, "RoofDither.shader"));
            Assert.That(dither, Does.Contain("_DitherFade"));
            Assert.That(dither, Does.Contain("Bayer4x4"));
        }

        private static void AssertMetaSettings(string metaPath, bool isSprite)
        {
            Assert.That(File.Exists(metaPath), Is.True, $"Missing Unity .meta: {metaPath}");
            string meta = File.ReadAllText(metaPath);
            Assert.That(meta, Does.Contain("filterMode: 0"), $"Point filtering required: {metaPath}");
            Assert.That(meta, Does.Contain("enableMipMap: 0"), $"Mipmaps must be disabled: {metaPath}");
            Assert.That(meta, Does.Contain("textureCompression: 0"), $"Uncompressed required: {metaPath}");
            Assert.That(meta, Does.Contain("spritePixelsToUnits: 32"), $"32px/m PPU required: {metaPath}");
            if (isSprite)
            {
                Assert.That(meta, Does.Contain("spritePivot: {x: 0.5, y: 0}"), $"Bottom-center pivot required: {metaPath}");
            }
        }

        private static (int MinX, int MaxX, int MinY, int MaxY, int Width, int Height) MeasureOpaqueBounds((int Width, int Height, byte[] Rgba) png)
        {
            int minX = png.Width, maxX = -1, minY = png.Height, maxY = -1;
            for (int y = 0; y < png.Height; y++)
            {
                for (int x = 0; x < png.Width; x++)
                {
                    byte a = png.Rgba[(y * png.Width + x) * 4 + 3];
                    if (a > 0)
                    {
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
                }
            }
            return (minX, maxX, minY, maxY, maxX - minX + 1, maxY - minY + 1);
        }

        private static (int Width, int Height, byte[] Rgba) DecodePngRgba(string path)
        {
            byte[] bytes = File.ReadAllBytes(path);
            int pos = 8; // Skip PNG signature
            int width = 0, height = 0;
            using var idatStream = new MemoryStream();

            while (pos + 8 <= bytes.Length)
            {
                int len = ReadBigEndianInt32(bytes, pos);
                string type = System.Text.Encoding.ASCII.GetString(bytes, pos + 4, 4);
                pos += 8;
                if (type == "IHDR")
                {
                    width = ReadBigEndianInt32(bytes, pos);
                    height = ReadBigEndianInt32(bytes, pos + 4);
                }
                else if (type == "IDAT")
                {
                    idatStream.Write(bytes, pos, len);
                }
                else if (type == "IEND")
                {
                    break;
                }
                pos += len + 4; // skip CRC
            }

            idatStream.Position = 2; // Skip 2-byte zlib header (CMF + FLG) for .NET Standard 2.1 DeflateStream
            using var deflate = new DeflateStream(idatStream, CompressionMode.Decompress);
            using var raw = new MemoryStream();
            deflate.CopyTo(raw);
            byte[] scanlines = raw.ToArray();

            int stride = width * 4;
            byte[] rgba = new byte[width * height * 4];
            for (int y = 0; y < height; y++)
            {
                int srcRow = y * (stride + 1);
                byte filter = scanlines[srcRow];
                int dstRow = y * stride;

                for (int i = 0; i < stride; i++)
                {
                    byte x = scanlines[srcRow + 1 + i];
                    byte a = i >= 4 ? rgba[dstRow + i - 4] : (byte)0;
                    byte b = y > 0 ? rgba[dstRow - stride + i] : (byte)0;
                    byte c = (y > 0 && i >= 4) ? rgba[dstRow - stride + i - 4] : (byte)0;

                    rgba[dstRow + i] = filter switch
                    {
                        0 => x,
                        1 => (byte)(x + a),
                        2 => (byte)(x + b),
                        3 => (byte)(x + ((a + b) >> 1)),
                        4 => (byte)(x + PaethPredictor(a, b, c)),
                        _ => throw new NotSupportedException($"Unsupported PNG filter {filter}")
                    };
                }
            }
            return (width, height, rgba);
        }

        private static byte PaethPredictor(byte a, byte b, byte c)
        {
            int p = a + b - c;
            int pa = Math.Abs(p - a);
            int pb = Math.Abs(p - b);
            int pc = Math.Abs(p - c);
            if (pa <= pb && pa <= pc) return a;
            if (pb <= pc) return b;
            return c;
        }

        private static int ReadBigEndianInt32(byte[] data, int offset) =>
            (data[offset] << 24) | (data[offset + 1] << 16) | (data[offset + 2] << 8) | data[offset + 3];
    }
}
