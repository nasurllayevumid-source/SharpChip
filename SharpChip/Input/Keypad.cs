namespace SharpEmu.Chip8.Input;

public class Keypad
{
    private bool[] _keys = new bool[16];
    private bool _waitingForKey;
    private byte? _keyPressed;

    public void KeyDown(byte key)
    {
        if (key < 16)
        {
            _keys[key] = true;
            if (_waitingForKey)
            {
                _keyPressed = key;
                _waitingForKey = false;
            }
        }
    }

    public void KeyUp(byte key)
    {
        if (key < 16) _keys[key] = false;
    }

    public bool IsKeyDown(byte key) => key < 16 && _keys[key];

    public byte? WaitForKey()
    {
        _waitingForKey = true;
        _keyPressed = null;
        while (_keyPressed == null)
        {
            Thread.Sleep(10);
        }
        return _keyPressed;
    }
}