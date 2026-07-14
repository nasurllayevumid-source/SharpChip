namespace SharpEmu.Chip8.Audio;

public class Sound
{
    public bool IsBeeping { get; private set; }

    public void PlayBeep() => IsBeeping = true;
    public void StopBeep() => IsBeeping = false;
}