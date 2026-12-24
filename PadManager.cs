using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using GB.Input;
using GB.Platform.Lobby;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngineInternal.Input;

namespace GangBeasts8P
{
    // Why this exists: on Windows the Unity Input System only sees Xbox controllers through
    // XInput, which has four slots, so a fifth controller never reaches the game. The game
    // itself pairs any Input System device with a player slot. This component reads every
    // gamepad through Windows.Gaming.Input and presents each one as an XInputControllerWindows
    // device (the type the game already handles), then removes Unity's own XInput devices so
    // nothing is counted twice.
    public unsafe class PadManager : MonoBehaviour
    {
        private const string Layout = "XInputControllerWindows";
        private const float RescanSeconds = 0.5f;

        // Unity StateEvent: InputEvent header (20 bytes) + state format (4) + state.
        [StructLayout(LayoutKind.Explicit, Size = 36)]
        private struct XInputStateEvent
        {
            [FieldOffset(0)] public int Type;
            [FieldOffset(4)] public ushort SizeInBytes;
            [FieldOffset(6)] public ushort DeviceId;
            [FieldOffset(8)] public double Time;
            [FieldOffset(16)] public int EventId;
            [FieldOffset(20)] public int StateFormat;
            [FieldOffset(24)] public XInputState State;
        }

        // Same layout as XINPUT_GAMEPAD and Unity's XInputControllerWindowsState.
        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        private struct XInputState : IEquatable<XInputState>
        {
            public ushort Buttons;
            public byte LeftTrigger, RightTrigger;
            public short LeftX, LeftY, RightX, RightY;

            public bool Equals(XInputState o)
            {
                return Buttons == o.Buttons && LeftTrigger == o.LeftTrigger && RightTrigger == o.RightTrigger
                    && LeftX == o.LeftX && LeftY == o.LeftY && RightX == o.RightX && RightY == o.RightY;
            }
        }

        private sealed class Pad
        {
            public IntPtr Handle;
            public InputDevice Device;
            public int DeviceId;
            public XInputState Last;
            public bool Seen;
            public bool Rumbling;
            public float RumbleUntil;
        }

        // The game normally stops a rumble itself; this only bounds one it never stops.
        private const float MaxRumbleSeconds = 5f;

        internal static PadManager Instance;
        private static bool s_rumbleErrorLogged;

        internal static void ReportRumbleError(Exception e)
        {
            if (!s_rumbleErrorLogged)
            {
                s_rumbleErrorLogged = true;
                Plugin.Logger.LogError("Rumble forwarding error: " + e);
            }
        }

        private Pad PadForUser(UnityInputSystemManager manager, int userIndex)
        {
            if (userIndex < 0)
            {
                return null;
            }
            foreach (Pad pad in _pads)
            {
                if (manager.FindUserWithDevice(pad.Device) == userIndex)
                {
                    return pad;
                }
            }
            return null;
        }

        internal void StartRumble(UnityInputSystemManager manager, int userIndex, float low, float high, float duration)
        {
            Pad pad = PadForUser(manager, userIndex);
            if (pad == null)
            {
                return;
            }
            Wgi.Vibrate(pad.Handle, Clamp01(low), Clamp01(high));
            pad.Rumbling = low > 0f || high > 0f;
            pad.RumbleUntil = Time.unscaledTime + (duration > 0f ? Math.Min(duration, MaxRumbleSeconds) : MaxRumbleSeconds);
            if (Plugin.VerboseLogging.Value)
            {
                Plugin.Logger.LogInfo("Rumble user " + userIndex + " low=" + low + " high=" + high + " for " + duration + "s");
            }
        }

        internal void StopRumble(UnityInputSystemManager manager, int userIndex)
        {
            Pad pad = PadForUser(manager, userIndex);
            if (pad != null && pad.Rumbling)
            {
                pad.Rumbling = false;
                Wgi.Vibrate(pad.Handle, 0, 0);
            }
        }

        private void Awake()
        {
            Instance = this;
        }

        private static readonly int FourCcState = FourCc('S', 'T', 'A', 'T');
        private static readonly int FourCcXInput = FourCc('X', 'I', 'N', 'P');

        private readonly List<Pad> _pads = new List<Pad>();
        private readonly List<IntPtr> _snapshot = new List<IntPtr>();
        private readonly List<InputDevice> _toRemove = new List<InputDevice>();
        private bool _wgiReady;
        private bool _failed;
        private float _nextScan;
        private float _nextStatus;
        private string _lastStatus;

        public PadManager(IntPtr ptr) : base(ptr)
        {
        }

        private void Update()
        {
            if (_failed || !Plugin.Enabled.Value)
            {
                return;
            }
            try
            {
                Tick();
            }
            catch (Exception e)
            {
                _failed = true;
                Plugin.Logger.LogError("Disabled after error: " + e);
            }
        }

        private void Tick()
        {
            if (!_wgiReady)
            {
                if (!Wgi.Init(out string error))
                {
                    _failed = true;
                    Plugin.Logger.LogError("Windows.Gaming.Input unavailable (" + error + "); leaving the game's input untouched.");
                    return;
                }
                _wgiReady = true;
            }

            float now = Time.unscaledTime;
            if (now >= _nextScan)
            {
                _nextScan = now + RescanSeconds;
                Rescan();
                RemoveNativeXInputDevices();
            }

            foreach (Pad pad in _pads)
            {
                if (pad.Rumbling && now >= pad.RumbleUntil)
                {
                    pad.Rumbling = false;
                    Wgi.Vibrate(pad.Handle, 0, 0);
                }
                if (!Wgi.Read(pad.Handle, out Wgi.Reading reading))
                {
                    continue;
                }
                XInputState state = Convert(reading);
                if (!state.Equals(pad.Last))
                {
                    pad.Last = state;
                    Send(pad.DeviceId, state);
                }
            }

            if (now >= _nextStatus)
            {
                _nextStatus = now + 3f;
                LogStatus();
            }
        }

        private void Rescan()
        {
            if (!Wgi.Snapshot(_snapshot))
            {
                return;
            }
            foreach (Pad pad in _pads)
            {
                pad.Seen = false;
            }
            foreach (IntPtr handle in _snapshot)
            {
                Pad known = _pads.Find(p => p.Handle == handle);
                if (known != null)
                {
                    known.Seen = true;
                    Wgi.Release(handle);
                    continue;
                }
                InputDevice device = InputSystem.AddDevice(Layout, null, null);
                _pads.Add(new Pad { Handle = handle, Device = device, DeviceId = device.deviceId, Seen = true });
                Plugin.Logger.LogInfo("Controller connected -> device " + device.name + " (" + _pads.Count + " total)");
            }
            for (int i = _pads.Count - 1; i >= 0; i--)
            {
                Pad pad = _pads[i];
                if (pad.Seen)
                {
                    continue;
                }
                _pads.RemoveAt(i);
                Plugin.Logger.LogInfo("Controller disconnected -> removing device " + pad.Device.name);
                InputSystem.RemoveDevice(pad.Device);
                Wgi.Release(pad.Handle);
            }
        }

        // Unity's own XInput devices would duplicate the first four controllers.
        private void RemoveNativeXInputDevices()
        {
            if (_pads.Count == 0)
            {
                return;
            }
            _toRemove.Clear();
            var devices = InputSystem.devices;
            for (int i = 0; i < devices.Count; i++)
            {
                InputDevice device = devices[i];
                if (device == null || device.layout != Layout)
                {
                    continue;
                }
                int id = device.deviceId;
                if (!_pads.Exists(p => p.DeviceId == id))
                {
                    _toRemove.Add(device);
                }
            }
            foreach (InputDevice device in _toRemove)
            {
                Plugin.Logger.LogInfo("Replacing built-in XInput device " + device.name);
                InputSystem.RemoveDevice(device);
            }
        }

        private static void Send(int deviceId, XInputState state)
        {
            XInputStateEvent e = default;
            e.Type = FourCcState;
            e.SizeInBytes = (ushort)sizeof(XInputStateEvent);
            e.DeviceId = (ushort)deviceId;
            e.Time = NativeInputSystem.currentTime;
            e.StateFormat = FourCcXInput;
            e.State = state;
            NativeInputSystem.QueueInputEvent((IntPtr)(&e));
        }

        private static XInputState Convert(Wgi.Reading r)
        {
            uint b = r.Buttons;
            ushort x = 0;
            if ((b & Wgi.DPadUp) != 0) x |= 0x0001;
            if ((b & Wgi.DPadDown) != 0) x |= 0x0002;
            if ((b & Wgi.DPadLeft) != 0) x |= 0x0004;
            if ((b & Wgi.DPadRight) != 0) x |= 0x0008;
            if ((b & Wgi.Menu) != 0) x |= 0x0010;
            if ((b & Wgi.View) != 0) x |= 0x0020;
            if ((b & Wgi.LeftThumb) != 0) x |= 0x0040;
            if ((b & Wgi.RightThumb) != 0) x |= 0x0080;
            if ((b & Wgi.LeftShoulder) != 0) x |= 0x0100;
            if ((b & Wgi.RightShoulder) != 0) x |= 0x0200;
            if ((b & Wgi.A) != 0) x |= 0x1000;
            if ((b & Wgi.B) != 0) x |= 0x2000;
            if ((b & Wgi.X) != 0) x |= 0x4000;
            if ((b & Wgi.Y) != 0) x |= 0x8000;
            return new XInputState
            {
                Buttons = x,
                LeftTrigger = (byte)Math.Round(Clamp01(r.LeftTrigger) * 255.0),
                RightTrigger = (byte)Math.Round(Clamp01(r.RightTrigger) * 255.0),
                LeftX = Axis(r.LeftX),
                LeftY = Axis(r.LeftY),
                RightX = Axis(r.RightX),
                RightY = Axis(r.RightY),
            };
        }

        private static double Clamp01(double v)
        {
            return v < 0 ? 0 : v > 1 ? 1 : v;
        }

        private static short Axis(double v)
        {
            return (short)Math.Round((v < -1 ? -1 : v > 1 ? 1 : v) * 32767.0);
        }

        private static int FourCc(char a, char b, char c, char d)
        {
            return (a << 24) | (b << 16) | (c << 8) | d;
        }

        private void LogStatus()
        {
            var sb = new StringBuilder();
            sb.Append("pads=").Append(_pads.Count);
            try
            {
                UnityInputSystemManager manager = FindObjectOfType<UnityInputSystemManager>();
                if (manager != null)
                {
                    sb.Append(" users=").Append(manager.GetNumUsers()).Append(" paired=[");
                    for (int i = 0; i < _pads.Count; i++)
                    {
                        sb.Append(i == 0 ? "" : ",").Append(manager.FindUserWithDevice(_pads[i].Device));
                    }
                    sb.Append(']');
                    var assigner = manager.DeviceAssigner;
                    sb.Append(" assigner=").Append(assigner == null ? "null" : new Il2CppSystem.Object(assigner.Pointer).GetIl2CppType().Name);
                }
                LocalBeastSetupTracker tracker = FindObjectOfType<LocalBeastSetupTracker>();
                if (tracker != null && tracker.PlayerInfo != null)
                {
                    sb.Append(" localSlots=").Append(tracker.PlayerInfo.Length).Append(" joined=").Append(tracker.TotalPlayers);
                }
            }
            catch (Exception e)
            {
                sb.Append(" (status error: ").Append(e.Message).Append(')');
            }
            string status = sb.ToString();
            if (status != _lastStatus || Plugin.VerboseLogging.Value)
            {
                _lastStatus = status;
                Plugin.Logger.LogInfo(status);
            }
        }
    }
}
