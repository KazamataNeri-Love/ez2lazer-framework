// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Runtime.InteropServices;
using NUnit.Framework;
using Veldrid;

namespace osu.Framework.Tests.Graphics
{
    [TestFixture]
    [NonParallelizable]
    public class VeldridSwapchainInitializationVulkanTest
    {
        private const int swapchain_size = 64;
        private const uint ws_visible = 0x10000000;
        private const uint ws_popup = 0x80000000;

        [Test]
        [Explicit("Requires a Windows Vulkan implementation and graphics surface.")]
        public void TestSwapchainImagesAreAcquiredBeforeUseAndPresented()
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

            try
            {
                Assert.That(window, Is.Not.EqualTo(IntPtr.Zero), $"CreateWindowEx failed with error {Marshal.GetLastWin32Error()}.");

                var options = new GraphicsDeviceOptions(debug: false, swapchainDepthFormat: null, syncToVerticalBlank: false);
                var swapchainDescription = new SwapchainDescription(
                    SwapchainSource.CreateWin32(window, GetModuleHandle(null)),
                    swapchain_size,
                    swapchain_size,
                    null,
                    false);

                using GraphicsDevice device = GraphicsDevice.CreateVulkan(options, swapchainDescription);

                Assert.That(device.BackendType, Is.EqualTo(GraphicsBackend.Vulkan));
                device.MainSwapchain.Resize(swapchain_size, swapchain_size);

                for (int i = 0; i < 6; i++)
                    device.SwapBuffers();

                device.MainSwapchain.Resize(swapchain_size, swapchain_size);

                for (int i = 0; i < 6; i++)
                    device.SwapBuffers();
            }
            finally
            {
                if (window != IntPtr.Zero)
                    DestroyWindow(window);
            }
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
