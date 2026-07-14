using System.Diagnostics;
using SharpEmu.Chip8.Core;
using SharpEmu.Chip8.Graphics;
using SharpEmu.Chip8.Input;
using SharpEmu.Chip8.Audio;

namespace SharpEmu.Chip8;

class Program
{
    private static bool _running = true;
    private const int INSTRUCTIONS_PER_SECOND = 700;
    private static readonly TimeSpan INSTRUCTION_INTERVAL = TimeSpan.FromMilliseconds(1000.0 / INSTRUCTIONS_PER_SECOND);

    static void Main(string[] args)
    {
        Console.WriteLine("╔══════════════════════════════════╗");
        Console.WriteLine("║     CHIP-8 Emulator v2.0        ║");
        Console.WriteLine("╚══════════════════════════════════╝");
        Console.WriteLine();

        var memory = new Memory();
        var registers = new Registers();
        var timers = new Timers();
        var display = new Display();
        var keypad = new Keypad();
        var sound = new Sound();

        var cpu = new CPU(memory, registers, timers, display, keypad, sound)
        {
            StrictMode = false
        };

        string romPath = args.Length > 0 ? args[0] : "roms/test.ch8";

        if (File.Exists(romPath))
        {
            byte[] rom = File.ReadAllBytes(romPath);
            memory.LoadRom(rom);
            Console.WriteLine($"ROM loaded: {romPath} ({rom.Length} bytes)");
        }
        else
        {
            Console.WriteLine($"ROM not found: {romPath}");
            return;
        }

        Console.WriteLine("Starting emulation... Press ESC to stop.");
        Console.WriteLine("  1 2 3 4  →  1 2 3 C");
        Console.WriteLine("  Q W E R  →  4 5 6 D");
        Console.WriteLine("  A S D F  →  7 8 9 E");
        Console.WriteLine("  Z X C V  →  A 0 B F");
        Console.WriteLine();

        var stopwatch = new Stopwatch();
        stopwatch.Start();

        Thread emulationThread = new Thread(() =>
        {
            while (_running)
            {
                var start = stopwatch.Elapsed;

                if (!cpu.Cycle())
                {
                    _running = false;
                    break;
                }

                var elapsed = stopwatch.Elapsed - start;
                var delay = INSTRUCTION_INTERVAL - elapsed;
                if (delay > TimeSpan.Zero)
                {
                    Thread.Sleep(delay);
                }
            }
        });
        emulationThread.Start();

        while (_running)
        {
            if (Console.KeyAvailable)
            {
                var key = Console.ReadKey(true);
                if (key.Key == ConsoleKey.Escape)
                {
                    _running = false;
                    break;
                }

                byte? chipKey = MapKey(key.Key);
                if (chipKey.HasValue)
                {
                    keypad.KeyDown(chipKey.Value);
                    while (Console.KeyAvailable) Console.ReadKey(true);
                    keypad.KeyUp(chipKey.Value);
                }
            }
            Thread.Sleep(10);
        }

        emulationThread.Join();
        Console.WriteLine("Emulator stopped.");
    }

    static byte? MapKey(ConsoleKey key)
    {
        return key switch
        {
            ConsoleKey.D1 => 0x1,
            ConsoleKey.D2 => 0x2,
            ConsoleKey.D3 => 0x3,
            ConsoleKey.D4 => 0xC,
            ConsoleKey.Q => 0x4,
            ConsoleKey.W => 0x5,
            ConsoleKey.E => 0x6,
            ConsoleKey.R => 0xD,
            ConsoleKey.A => 0x7,
            ConsoleKey.S => 0x8,
            ConsoleKey.D => 0x9,
            ConsoleKey.F => 0xE,
            ConsoleKey.Z => 0xA,
            ConsoleKey.X => 0x0,
            ConsoleKey.C => 0xB,
            ConsoleKey.V => 0xF,
            _ => null
        };
    }
}