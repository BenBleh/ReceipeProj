namespace Nibbles.Services;

public static class AlarmSound
{
    public static byte[] CreateWave()
    {
        const int rate = 22050, seconds = 2, samples = rate * seconds;
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write("RIFF"u8);
        writer.Write(36 + samples * 2);
        writer.Write("WAVEfmt "u8);
        writer.Write(16);
        writer.Write((short)1);
        writer.Write((short)1);
        writer.Write(rate);
        writer.Write(rate * 2);
        writer.Write((short)2);
        writer.Write((short)16);
        writer.Write("data"u8);
        writer.Write(samples * 2);
        for (var i = 0; i < samples; i++)
        {
            var time = (double)i / rate;
            var pulse = time % 0.5;
            var envelope = pulse < 0.3 ? Math.Min(1, pulse / 0.02) * Math.Min(1, (0.3 - pulse) / 0.04) : 0;
            writer.Write((short)(6500 * envelope * (Math.Sin(2 * Math.PI * 660 * time) + 0.3 * Math.Sin(2 * Math.PI * 880 * time))));
        }
        return stream.ToArray();
    }
}
