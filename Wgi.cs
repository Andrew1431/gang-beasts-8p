using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace GangBeasts8P
{
    // Minimal hand-rolled binding to Windows.Gaming.Input.Gamepad. Unlike XInput it has no
    // four-controller limit. Raw COM vtable calls keep the plugin free of WinRT projection
    // dependencies, which BepInEx's bundled .NET runtime does not ship.
    internal static unsafe class Wgi
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct Reading
        {
            public ulong Timestamp;
            public uint Buttons;
            public double LeftTrigger, RightTrigger, LeftX, LeftY, RightX, RightY;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct Vibration
        {
            public double LeftMotor, RightMotor, LeftTrigger, RightTrigger;
        }

        // Windows.Gaming.Input.GamepadButtons
        public const uint Menu = 1, View = 2, A = 4, B = 8, X = 16, Y = 32,
            DPadUp = 64, DPadDown = 128, DPadLeft = 256, DPadRight = 512,
            LeftShoulder = 1024, RightShoulder = 2048, LeftThumb = 4096, RightThumb = 8192;

        [DllImport("combase.dll")]
        private static extern int RoInitialize(int type);

        [DllImport("combase.dll")]
        private static extern int RoGetActivationFactory(IntPtr classId, ref Guid iid, out IntPtr factory);

        [DllImport("combase.dll", CharSet = CharSet.Unicode)]
        private static extern int WindowsCreateString(string source, int length, out IntPtr hstring);

        [DllImport("combase.dll")]
        private static extern int WindowsDeleteString(IntPtr hstring);

        private static IntPtr s_statics;

        public static bool Init(out string error)
        {
            error = null;
            if (s_statics != IntPtr.Zero)
            {
                return true;
            }
            // Fails harmlessly if the thread already has an apartment (Unity's main thread does).
            RoInitialize(1);
            const string cls = "Windows.Gaming.Input.Gamepad";
            int hr = WindowsCreateString(cls, cls.Length, out IntPtr name);
            if (hr < 0)
            {
                error = "WindowsCreateString 0x" + hr.ToString("X8");
                return false;
            }
            Guid iid = new Guid("8bbce529-d49c-39e9-9560-e47dde96b7c8"); // IGamepadStatics
            hr = RoGetActivationFactory(name, ref iid, out s_statics);
            WindowsDeleteString(name);
            if (hr < 0)
            {
                s_statics = IntPtr.Zero;
                error = "RoGetActivationFactory 0x" + hr.ToString("X8");
                return false;
            }
            return true;
        }

        private static void** Vtbl(IntPtr p)
        {
            return *(void***)p;
        }

        // Fills 'pads' with one owned IGamepad reference per connected gamepad.
        public static bool Snapshot(List<IntPtr> pads)
        {
            pads.Clear();
            if (s_statics == IntPtr.Zero)
            {
                return false;
            }
            IntPtr view;
            // IGamepadStatics::get_Gamepads
            if (((delegate* unmanaged[Stdcall]<IntPtr, IntPtr*, int>)Vtbl(s_statics)[10])(s_statics, &view) < 0 || view == IntPtr.Zero)
            {
                return false;
            }
            uint count;
            // IVectorView::get_Size, IVectorView::GetAt
            if (((delegate* unmanaged[Stdcall]<IntPtr, uint*, int>)Vtbl(view)[7])(view, &count) >= 0)
            {
                for (uint i = 0; i < count; i++)
                {
                    IntPtr pad;
                    if (((delegate* unmanaged[Stdcall]<IntPtr, uint, IntPtr*, int>)Vtbl(view)[6])(view, i, &pad) >= 0 && pad != IntPtr.Zero)
                    {
                        pads.Add(pad);
                    }
                }
            }
            Release(view);
            return true;
        }

        public static bool Read(IntPtr pad, out Reading reading)
        {
            Reading r = default;
            // IGamepad::GetCurrentReading
            int hr = ((delegate* unmanaged[Stdcall]<IntPtr, Reading*, int>)Vtbl(pad)[8])(pad, &r);
            reading = r;
            return hr >= 0;
        }

        public static void Vibrate(IntPtr pad, double left, double right)
        {
            Vibration v = new Vibration { LeftMotor = left, RightMotor = right };
            // IGamepad::put_Vibration
            ((delegate* unmanaged[Stdcall]<IntPtr, Vibration, int>)Vtbl(pad)[7])(pad, v);
        }

        public static void Release(IntPtr p)
        {
            if (p != IntPtr.Zero)
            {
                ((delegate* unmanaged[Stdcall]<IntPtr, uint>)Vtbl(p)[2])(p);
            }
        }
    }
}
