namespace SharpEmu.Chip8.Graphics;

public class Display
{
    public bool[,] Pixels { get; private set; } = new bool[64, 32];
    public bool DrawFlag { get; set; }

    public void Clear()
    {
        Array.Clear(Pixels, 0, Pixels.Length);
        DrawFlag = true;
    }

    public bool DrawSprite(byte[] sprite, byte x, byte y)
    {
        bool collision = false;

        for (int row = 0; row < sprite.Length; row++)
        {
            for (int col = 0; col < 8; col++)
            {
                bool pixel = (sprite[row] & (0x80 >> col)) != 0;
                int px = (x + col) % 64;
                int py = (y + row) % 32;

                if (pixel)
                {
                    if (Pixels[px, py]) collision = true;
                    Pixels[px, py] ^= pixel;
                }
            }
        }

        DrawFlag = true;
        return collision;
    }
}