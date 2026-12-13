namespace ControlzEx.Tests
{
    using System;
    using System.Windows;
    using System.Windows.Controls;
    using System.Windows.Interop;
    using ControlzEx.Behaviors;
    using ControlzEx.Controls.Internal;
    using ControlzEx.Native;
    using ControlzEx.Tests.TestClasses;
    using global::Windows.Win32;
    using global::Windows.Win32.Foundation;
    using NUnit.Framework;

    [TestFixture]
    public class WindowChromeWindowTest
    {
        [Test]
        public void TestShow()
        {
            var windowChromeWindow = new WindowChromeWindow();
            windowChromeWindow.Show();
            windowChromeWindow.Close();
        }

        [Test]
        [TestCase(ResizeMode.NoResize, false)]
        [TestCase(ResizeMode.CanMinimize, false)]
        [TestCase(ResizeMode.CanResize, true)]
        [TestCase(ResizeMode.CanResizeWithGrip, true)]
        public void TestWindowBorderHitTestRespectsResizeMode(ResizeMode resizeMode, bool canResize)
        {
            using var window = new WindowChromeTestWindow { ResizeMode = resizeMode };
            UITestHelper.DoEvents();

            var hitTestResult = HitTestLeftEdge(new WindowInteropHelper(window).Handle);

            Assert.That(hitTestResult, Is.EqualTo(canResize ? HT.LEFT : HT.CLIENT));
        }

        [Test]
        [TestCase(ResizeMode.NoResize, false)]
        [TestCase(ResizeMode.CanMinimize, false)]
        [TestCase(ResizeMode.CanResize, true)]
        [TestCase(ResizeMode.CanResizeWithGrip, true)]
        public void TestGlowWindowHitTestRespectsResizeMode(ResizeMode resizeMode, bool canResize)
        {
            using var window = new WindowChromeTestWindow { ResizeMode = resizeMode };
            UITestHelper.DoEvents();

            using var glowWindow = new GlowWindow(window, new GlowWindowBehavior(), Dock.Left)
            {
                Left = 91,
                Top = 100,
                Width = 9,
                Height = 300
            };

            var hitTestResult = HitTestLeftEdge(glowWindow.Handle);

            Assert.That(hitTestResult, Is.EqualTo(canResize ? HT.LEFT : HT.NOWHERE));
        }

        private static HT HitTestLeftEdge(IntPtr handle)
        {
            var hwnd = new HWND(handle);
            Assert.That((bool)PInvoke.GetWindowRect(hwnd, out var rect), Is.True);

            var x = rect.left + 1;
            var y = rect.top + ((rect.bottom - rect.top) / 2);
            var lParam = (nint)((y << 16) | (x & 0xFFFF));

            return (HT)(int)(nint)PInvoke.SendMessage(hwnd, (uint)WM.NCHITTEST, default, lParam);
        }
    }
}
