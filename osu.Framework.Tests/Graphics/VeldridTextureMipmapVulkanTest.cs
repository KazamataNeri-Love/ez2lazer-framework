// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Runtime.InteropServices;
using NUnit.Framework;
using osu.Framework.Development;
using osu.Framework.Graphics.Imaging;
using osu.Framework.Graphics.Textures;
using osu.Framework.Graphics.Veldrid;
using osu.Framework.Graphics.Veldrid.Textures;
using osuTK;
using Veldrid;
using FrameworkTexture = osu.Framework.Graphics.Textures.Texture;

namespace osu.Framework.Tests.Graphics
{
    [TestFixture]
    [NonParallelizable]
    public class VeldridTextureMipmapVulkanTest
    {
        private const int texture_size = 64;

        [Test]
        [Explicit("Requires a Vulkan-capable graphics device.")]
        public void TestUploadedTextureGeneratesReadableMipmaps()
        {
            bool wasDrawThread = ThreadSafety.IsDrawThread;
            ThreadSafety.IsDrawThread = true;

            var renderer = new VeldridRenderer();
            FrameworkTexture? texture = null;

            try
            {
                renderer.InitialiseOffline(texture_size, texture_size, depth: false, backend: GraphicsBackend.Vulkan, debug: false);

                Assert.That(renderer.Device.BackendType, Is.EqualTo(GraphicsBackend.Vulkan));

                texture = renderer.CreateTexture(texture_size, texture_size, manualMipmaps: false, filteringMode: TextureFilteringMode.Linear, wrapModeS: WrapMode.None, wrapModeT: WrapMode.None, initialisationColour: null);

                uploadAndVerify(renderer, texture, new Rgba32(32, 96, 160));
                uploadAndVerify(renderer, texture, new Rgba32(192, 64, 24));
            }
            finally
            {
                if (texture?.NativeTexture is VeldridTexture nativeTexture)
                    nativeTexture.Dispose();

                if (renderer.IsInitialised)
                    renderer.DisposeOffline();

                ThreadSafety.IsDrawThread = wasDrawThread;
            }
        }

        private static void uploadAndVerify(VeldridRenderer renderer, FrameworkTexture texture, Rgba32 colour)
        {
            texture.SetData(new TextureUpload(new RgbaImage(texture_size, texture_size, colour)));

            renderer.BeginFrame(new Vector2(texture_size));
            Assert.That(renderer.BindTexture(texture, 0, WrapMode.None, WrapMode.None), Is.True);
            renderer.FinishFrame();
            renderer.WaitForGpu();

            var source = ((VeldridTexture)texture.NativeTexture).GetResourceList()[0].Texture;
            Assert.That(source.MipLevels, Is.EqualTo(7));

            using CommandList commands = renderer.Device.ResourceFactory.CreateCommandList();

            for (uint mipLevel = 0; mipLevel < source.MipLevels; mipLevel++)
            {
                uint width = (uint)Math.Max(1, texture_size >> (int)mipLevel);
                uint height = (uint)Math.Max(1, texture_size >> (int)mipLevel);
                using Veldrid.Texture staging = renderer.Factory.CreateTexture(TextureDescription.Texture2D(
                    width,
                    height,
                    1,
                    1,
                    PixelFormat.R8G8B8A8UNorm,
                    TextureUsage.Staging));

                commands.Begin();
                commands.CopyTexture(source, 0, 0, 0, mipLevel, 0, staging, 0, 0, 0, 0, 0, width, height, 1, 1);
                commands.End();
                renderer.Device.SubmitCommands(commands);
                renderer.Device.WaitForIdle();

                MappedResource mapped = renderer.Device.Map(staging, MapMode.Read);

                try
                {
                    int maxChannelDelta = 0;

                    for (int y = 0; y < height; y++)
                    {
                        for (int x = 0; x < width; x++)
                        {
                            int pixelOffset = checked(y * (int)mapped.RowPitch + x * 4);
                            maxChannelDelta = Math.Max(maxChannelDelta, Math.Abs(Marshal.ReadByte(mapped.Data, pixelOffset) - colour.R));
                            maxChannelDelta = Math.Max(maxChannelDelta, Math.Abs(Marshal.ReadByte(mapped.Data, pixelOffset + 1) - colour.G));
                            maxChannelDelta = Math.Max(maxChannelDelta, Math.Abs(Marshal.ReadByte(mapped.Data, pixelOffset + 2) - colour.B));
                            maxChannelDelta = Math.Max(maxChannelDelta, Math.Abs(Marshal.ReadByte(mapped.Data, pixelOffset + 3) - colour.A));
                        }
                    }

                    Assert.That(maxChannelDelta, Is.LessThanOrEqualTo(1), $"Mip level {mipLevel} differed from the uploaded colour.");
                }
                finally
                {
                    renderer.Device.Unmap(staging);
                }
            }
        }
    }
}
