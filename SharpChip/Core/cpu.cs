using System.Diagnostics;
using SharpEmu.Chip8.Graphics;
using SharpEmu.Chip8.Input;
using SharpEmu.Chip8.Audio;

namespace SharpEmu.Chip8.Core;

public class CPU
{
    private const int MEMORY_SIZE = 4096;
    private const int STACK_SIZE = 16;
    private const int REGISTER_COUNT = 16;
    private const int VF = 0xF;
    private const int FONT_CHARS = 16;
    private const int FONT_HEIGHT = 5;
    private const int TIMER_TICK_MS = 16;

    private readonly Memory _memory;
    private readonly Registers _registers;
    private readonly Timers _timers;
    private readonly Display _display;
    private readonly Keypad _keypad;
    private readonly Sound _sound;
    private readonly Random _random = Random.Shared;
    private readonly Stopwatch _timerStopwatch = new Stopwatch();
    private long _timerAccumulator;

    public bool UseModernShift { get; set; } = true;
    public bool UseModernStore { get; set; } = true;
    public bool StrictMode { get; set; } = true;

    public CPU(Memory memory, Registers registers, Timers timers, Display display, Keypad keypad, Sound sound)
    {
        _memory = memory;
        _registers = registers;
        _timers = timers;
        _display = display;
        _keypad = keypad;
        _sound = sound;
        _timerStopwatch.Start();
    }

    public bool Cycle()
    {
        try
        {
            if (_registers.PC >= MEMORY_SIZE - 1)
                throw new InvalidOperationException($"PC out of range: 0x{_registers.PC:X4}");

            ushort opcode = (ushort)((_memory.Read(_registers.PC) << 8) | _memory.Read(_registers.PC + 1));
            _registers.PC += 2;

            Execute(opcode);
            UpdateTimers();

            return true;
        }
        catch (Exception ex)
        {
            if (StrictMode)
                throw;
            
            Console.WriteLine($"ERROR at PC 0x{_registers.PC:X4}: {ex.Message}");
            return false;
        }
    }

    private void UpdateTimers()
    {
        _timerAccumulator += _timerStopwatch.ElapsedMilliseconds;
        _timerStopwatch.Restart();

        while (_timerAccumulator >= TIMER_TICK_MS)
        {
            _timers.Tick();
            _timerAccumulator -= TIMER_TICK_MS;

            if (_timers.SoundTimer > 0)
                _sound.PlayBeep();
            else
                _sound.StopBeep();
        }
    }

    private void Execute(ushort opcode)
    {
        ushort nnn = (ushort)(opcode & 0x0FFF);
        byte n = (byte)(opcode & 0x000F);
        byte x = (byte)((opcode & 0x0F00) >> 8);
        byte y = (byte)((opcode & 0x00F0) >> 4);
        byte kk = (byte)(opcode & 0x00FF);

        switch (opcode & 0xF000)
        {
            case 0x0000: Execute0xxx(opcode); break;
            case 0x1000: Execute1xxx(nnn); break;
            case 0x2000: Execute2xxx(nnn); break;
            case 0x3000: Execute3xxx(x, kk); break;
            case 0x4000: Execute4xxx(x, kk); break;
            case 0x5000: Execute5xxx(opcode, x, y); break;
            case 0x6000: Execute6xxx(x, kk); break;
            case 0x7000: Execute7xxx(x, kk); break;
            case 0x8000: Execute8xxx(opcode, x, y); break;
            case 0x9000: Execute9xxx(opcode, x, y); break;
            case 0xA000: ExecuteAxxx(nnn); break;
            case 0xB000: ExecuteBxxx(nnn); break;
            case 0xC000: ExecuteCxxx(x, kk); break;
            case 0xD000: ExecuteDxxx(x, y, n); break;
            case 0xE000: ExecuteExxx(opcode, x); break;
            case 0xF000: ExecuteFxxx(opcode, x); break;
            default:
                throw new InvalidOperationException($"Unknown opcode: 0x{opcode:X4} at PC 0x{_registers.PC:X4}");
        }
    }

    private void Execute0xxx(ushort opcode)
    {
        switch (opcode & 0x00FF)
        {
            case 0x00E0:
                _display.Clear();
                break;
            case 0x00EE:
                if (_registers.SP == 0)
                    throw new InvalidOperationException($"Stack underflow at PC 0x{_registers.PC:X4}");
                _registers.PC = _registers.Stack[--_registers.SP];
                break;
            default:
                throw new InvalidOperationException($"Unknown opcode: 0x{opcode:X4} at PC 0x{_registers.PC:X4}");
        }
    }

    private void Execute1xxx(ushort nnn) => _registers.PC = nnn;

    private void Execute2xxx(ushort nnn)
    {
        if (_registers.SP >= STACK_SIZE)
            throw new InvalidOperationException($"Stack overflow at PC 0x{_registers.PC:X4}");
        _registers.Stack[_registers.SP++] = _registers.PC;
        _registers.PC = nnn;
    }

    private void Execute3xxx(byte x, byte kk)
    {
        if (_registers.V[x] == kk) _registers.PC += 2;
    }

    private void Execute4xxx(byte x, byte kk)
    {
        if (_registers.V[x] != kk) _registers.PC += 2;
    }

    private void Execute5xxx(ushort opcode, byte x, byte y)
    {
        if ((opcode & 0x000F) != 0)
            throw new InvalidOperationException($"Unknown opcode: 0x{opcode:X4} at PC 0x{_registers.PC:X4}");
        if (_registers.V[x] == _registers.V[y]) _registers.PC += 2;
    }

    private void Execute6xxx(byte x, byte kk) => _registers.V[x] = kk;

    private void Execute7xxx(byte x, byte kk) => _registers.V[x] += kk;

    private void Execute8xxx(ushort opcode, byte x, byte y)
    {
        switch (opcode & 0x000F)
        {
            case 0x0:
                _registers.V[x] = _registers.V[y];
                break;
            case 0x1:
                _registers.V[x] |= _registers.V[y];
                break;
            case 0x2:
                _registers.V[x] &= _registers.V[y];
                break;
            case 0x3:
                _registers.V[x] ^= _registers.V[y];
                break;
            case 0x4:
                ushort sum = (ushort)(_registers.V[x] + _registers.V[y]);
                _registers.V[VF] = (byte)(sum > byte.MaxValue ? 1 : 0);
                _registers.V[x] = (byte)sum;
                break;
            case 0x5:
                _registers.V[VF] = (byte)(_registers.V[x] > _registers.V[y] ? 1 : 0);
                _registers.V[x] -= _registers.V[y];
                break;
            case 0x6:
                if (UseModernShift)
                {
                    _registers.V[VF] = (byte)(_registers.V[x] & 0x1);
                    _registers.V[x] >>= 1;
                }
                else
                {
                    _registers.V[x] = _registers.V[y];
                    _registers.V[VF] = (byte)(_registers.V[x] & 0x1);
                    _registers.V[x] >>= 1;
                }
                break;
            case 0x7:
                _registers.V[VF] = (byte)(_registers.V[y] > _registers.V[x] ? 1 : 0);
                _registers.V[x] = (byte)(_registers.V[y] - _registers.V[x]);
                break;
            case 0xE:
                if (UseModernShift)
                {
                    _registers.V[VF] = (byte)((_registers.V[x] & 0x80) >> 7);
                    _registers.V[x] <<= 1;
                }
                else
                {
                    _registers.V[x] = _registers.V[y];
                    _registers.V[VF] = (byte)((_registers.V[x] & 0x80) >> 7);
                    _registers.V[x] <<= 1;
                }
                break;
            default:
                throw new InvalidOperationException($"Unknown opcode: 0x{opcode:X4} at PC 0x{_registers.PC:X4}");
        }
    }

    private void Execute9xxx(ushort opcode, byte x, byte y)
    {
        if ((opcode & 0x000F) != 0)
            throw new InvalidOperationException($"Unknown opcode: 0x{opcode:X4} at PC 0x{_registers.PC:X4}");
        if (_registers.V[x] != _registers.V[y]) _registers.PC += 2;
    }

    private void ExecuteAxxx(ushort nnn) => _registers.I = nnn;

    private void ExecuteBxxx(ushort nnn) => _registers.PC = (ushort)(nnn + _registers.V[0]);

    private void ExecuteCxxx(byte x, byte kk) => _registers.V[x] = (byte)(_random.Next(byte.MaxValue + 1) & kk);

    private void ExecuteDxxx(byte x, byte y, byte n)
    {
        if (_registers.I + n >= MEMORY_SIZE)
            throw new InvalidOperationException($"Memory overflow at I=0x{_registers.I:X4}, n={n}");

        byte[] sprite = new byte[n];
        for (int i = 0; i < n; i++)
        {
            sprite[i] = _memory.Read((ushort)(_registers.I + i));
        }

        bool collision = _display.DrawSprite(sprite, _registers.V[x], _registers.V[y]);
        _registers.V[VF] = (byte)(collision ? 1 : 0);
    }

    private void ExecuteExxx(ushort opcode, byte x)
    {
        switch (opcode & 0x00FF)
        {
            case 0x9E:
                if (_keypad.IsKeyDown(_registers.V[x])) _registers.PC += 2;
                break;
            case 0xA1:
                if (!_keypad.IsKeyDown(_registers.V[x])) _registers.PC += 2;
                break;
            default:
                throw new InvalidOperationException($"Unknown opcode: 0x{opcode:X4} at PC 0x{_registers.PC:X4}");
        }
    }

    private void ExecuteFxxx(ushort opcode, byte x)
    {
        switch (opcode & 0x00FF)
        {
            case 0x07:
                _registers.V[x] = _timers.DelayTimer;
                break;
            case 0x0A:
                byte? key = _keypad.GetKeyPress();
                if (!key.HasValue)
                {
                    _registers.PC -= 2;
                    return;
                }
                _registers.V[x] = key.Value;
                break;
            case 0x15:
                _timers.DelayTimer = _registers.V[x];
                break;
            case 0x18:
                _timers.SoundTimer = _registers.V[x];
                break;
            case 0x1E:
                if (_registers.I + _registers.V[x] >= MEMORY_SIZE)
                    throw new InvalidOperationException($"Memory overflow at I=0x{_registers.I:X4}, Vx={_registers.V[x]}");
                _registers.I += _registers.V[x];
                break;
            case 0x29:
                if (_registers.V[x] >= FONT_CHARS)
                    throw new InvalidOperationException($"Invalid font index: {_registers.V[x]} (max {FONT_CHARS - 1})");
                _registers.I = (ushort)(_registers.V[x] * FONT_HEIGHT);
                break;
            case 0x33:
                if (_registers.I + 2 >= MEMORY_SIZE)
                    throw new InvalidOperationException($"Memory overflow at I=0x{_registers.I:X4} + 2");
                byte val = _registers.V[x];
                _memory.Write(_registers.I, (byte)(val / 100));
                _memory.Write((ushort)(_registers.I + 1), (byte)((val / 10) % 10));
                _memory.Write((ushort)(_registers.I + 2), (byte)(val % 10));
                break;
            case 0x55:
                if (_registers.I + x >= MEMORY_SIZE)
                    throw new InvalidOperationException($"Memory overflow at I=0x{_registers.I:X4}, x={x}");
                for (int i = 0; i <= x; i++)
                    _memory.Write((ushort)(_registers.I + i), _registers.V[i]);
                if (!UseModernStore)
                    _registers.I += (ushort)(x + 1);
                break;
            case 0x65:
                if (_registers.I + x >= MEMORY_SIZE)
                    throw new InvalidOperationException($"Memory overflow at I=0x{_registers.I:X4}, x={x}");
                for (int i = 0; i <= x; i++)
                    _registers.V[i] = _memory.Read((ushort)(_registers.I + i));
                if (!UseModernStore)
                    _registers.I += (ushort)(x + 1);
                break;
            default:
                throw new InvalidOperationException($"Unknown opcode: 0x{opcode:X4} at PC 0x{_registers.PC:X4}");
        }
    }
}