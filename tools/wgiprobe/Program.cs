using System;
using System.Collections.Generic;
using System.Threading;
using GangBeasts8P;

// Prints how many gamepads Windows.Gaming.Input reports, to check the binding outside the game.
// Readings stay zero unless this console window has focus.
if (!Wgi.Init(out string error))
{
    Console.WriteLine("Init failed: " + error);
    return 1;
}
var pads = new List<IntPtr>();
int seconds = args.Length > 0 ? int.Parse(args[0]) : 3;
for (int i = 0; i < seconds * 4; i++)
{
    Wgi.Snapshot(pads);
    Console.Write("pads=" + pads.Count);
    foreach (IntPtr p in pads)
    {
        Wgi.Read(p, out Wgi.Reading r);
        Console.Write($"  [{p.ToInt64():X} b={r.Buttons} lx={r.LeftX:F2} ly={r.LeftY:F2} lt={r.LeftTrigger:F2}]");
        Wgi.Release(p);
    }
    Console.WriteLine();
    Thread.Sleep(250);
}
return 0;
