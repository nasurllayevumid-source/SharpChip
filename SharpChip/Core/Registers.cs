namespace SharpEmu.Chip8.Core;

public class Registers
{
    public byte[] V { get; private set; } = new byte[16];
    public ushort I { get; set; }
    public ushort PC { get; set; } = 0x200;
    public ushort SP { get; set; }
    public ushort[] Stack { get; private set; } = new ushort[16];
}