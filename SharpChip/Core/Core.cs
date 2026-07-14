namespace SharpEmu.Chip8.Core;

public class Memory
{
    private const int MEMORY_SIZE = 4096;
    private const int FONT_HEIGHT = 5;

    private readonly byte[] _ram = new byte[MEMORY_SIZE];

    public Memory()
    {
        byte[] font = {
            0xF0, 0x90, 0x90, 0x90, 0xF0,
            0x20, 0x60, 0x20, 0x20, 0x70,
            0xF0, 0x10, 0xF0, 0x80, 0xF0,
            0xF0, 0x10, 0xF0, 0x10, 0xF0,
            0x90, 0x90, 0xF0, 0x10, 0x10,
            0xF0, 0x80, 0xF0, 0x10, 0xF0,
            0xF0, 0x80, 0xF0, 0x90, 0xF0,
            0xF0, 0x10, 0x20, 0x40, 0x40,
            0xF0, 0x90, 0xF0, 0x90, 0xF0,
            0xF0, 0x90, 0xF0, 0x10, 0xF0,
            0xF0, 0x90, 0xF0, 0x90, 0x90,
            0xE0, 0x90, 0xE0, 0x90, 0xE0,
            0xF0, 0x80, 0x80, 0x80, 0xF0,
            0xE0, 0x90, 0x90, 0x90, 0xE0,
            0xF0, 0x80, 0xF0, 0x80, 0xF0,
            0xF0, 0x80, 0xF0, 0x80, 0x80
        };

        Array.Copy(font, 0, _ram, 0, font.Length);
    }

    public byte Read(ushort address)
    {
        if (address >= MEMORY_SIZE)
            throw new IndexOutOfRangeException($"Memory read at 0x{address:X4} out of range (max 0x{MEMORY_SIZE - 1:X4})");
        return _ram[address];
    }

    public void Write(ushort address, byte value)
    {
        if (address >= MEMORY_SIZE)
            throw new IndexOutOfRangeException($"Memory write at 0x{address:X4} out of range (max 0x{MEMORY_SIZE - 1:X4})");
        _ram[address] = value;
    }

    public void LoadRom(byte[] data)
    {
        const int ROM_START = 0x200;
        if (data.Length > MEMORY_SIZE - ROM_START)
            throw new InvalidOperationException($"ROM too large: {data.Length} bytes (max {MEMORY_SIZE - ROM_START})");
        Array.Copy(data, 0, _ram, ROM_START, data.Length);
    }
}