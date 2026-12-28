// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Drawing;
using System.Runtime.InteropServices;
using NUnit.Framework;
using osu.Framework.Graphics.Veldrid;
using osu.Framework.Platform;
using Veldrid;

namespace osu.Framework.Tests.Graphics
{
    [TestFixture]
    [NonParallelizable]
    public class VeldridSwapchainStencilVulkanTest
    {
        private const int swapchain_size = 64;
        private const uint ws_visible = 0x10000000;
        private const uint ws_popup = 0x80000000;

        [Test]
        [Explicit("Requires a Windows Vulkan implementation and graphics surface.")]
        [CancelAfter(10000)]
        public void TestVulkanSwapchainHasStencilCapableDepthAttachment()
        {
            Assert.That(OperatingSystem.IsWindows(), Is.True);

            IntPtr window = CreateWindowEx(
                0,
                "STATIC",
                string.Empty,
                ws_visible | ws_popup,
                -32000,
                -32000,
                swapchain_size,
                swapchain_size,
                IntPtr.Zero,
                IntPtr.Zero,
                GetModuleHandle(null),
                IntPtr.Zero);

            VeldridDevice? device = null;

            try
            {
                Assert.That(window, Is.Not.EqualTo(IntPtr.Zero), $"CreateWindowEx failed with error {Marshal.GetLastWin32Error()}.");

                var surface = new HiddenVulkanSurface(window);
                PixelFormat expectedFormat = VeldridDevice.GetSwapchainDepthFormat(GraphicsSurfaceType.Vulkan);
                Assert.That(expectedFormat, Is.AnyOf(PixelFormat.D24UNormS8UInt, PixelFormat.D32FloatS8UInt));

                device = new VeldridDevice(surface);
                Framebuffer framebuffer = device.Device.MainSwapchain.Framebuffer;

                Assert.That(framebuffer.DepthTarget.HasValue, Is.True);
                Assert.That(framebuffer.DepthTarget!.Value.Target.Format, Is.EqualTo(expectedFormat));
            }
            finally
            {
                if (device != null)
                {
                    device.Device.WaitForIdle();
                    device.Device.Dispose();
                }

                if (window != IntPtr.Zero)
                    DestroyWindow(window);
            }
        }

        private sealed class HiddenVulkanSurface : IGraphicsSurface
        {
            public IntPtr WindowHandle { get; }

            public GraphicsSurfaceType Type => GraphicsSurfaceType.Vulkan;

            public HiddenVulkanSurface(IntPtr window)
                => WindowHandle = window;

            public void Initialise()
            {
            }

            public Size GetDrawableSize() => new Size(swapchain_size, swapchain_size);
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr CreateWindowEx(
            uint extendedStyle,
            string className,
            string windowName,
            uint style,
            int x,
            int y,
            int width,
            int height,
            IntPtr parentWindow,
            IntPtr menu,
            IntPtr instance,
            IntPtr parameter);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool DestroyWindow(IntPtr window);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string? moduleName);
    }
}
