namespace SharpEmu.Chip8.Core;

public class Timers
{
    public byte DelayTimer { get; set; }
    public byte SoundTimer { get; set; }

    public void Tick()
    {
        if (DelayTimer > 0) DelayTimer--;
        if (SoundTimer > 0) SoundTimer--;
    }
}