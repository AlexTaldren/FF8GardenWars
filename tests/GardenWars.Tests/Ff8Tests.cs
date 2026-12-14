using GardenWars.Core;
using GardenWars.Ff8;

namespace GardenWars.Tests;

public class Ff8TextTests
{
    [Theory]
    [InlineData("Dr. Kadowaki\n“How are you feeling?”")]
    [InlineData("{0330}, take this.")]
    [InlineData("The {0625}“Open”{0627} rule{01}x")]
    public void Encode_then_decode_round_trips(string text) =>
        Assert.Equal(text, Ff8Text.Decode(Ff8Text.Encode(text)));

    [Fact]
    public void Letters_use_the_FF8_table()
    {
        var bytes = Ff8Text.Encode("Aa0 ");
        Assert.Equal(new byte[] { 0x45, 0x5F, 0x21, 0x20, 0x00 }, bytes);
    }

    [Fact]
    public void Unknown_characters_are_rejected() =>
        Assert.Throws<FormatException>(() => Ff8Text.Encode("é"));
}

public class MsdTests
{
    [Fact]
    public void Msd_rebuild_round_trips()
    {
        var msd = new MsdFile();
        msd.RawStrings.Add(Ff8Text.Encode("one"));
        msd.RawStrings.Add(Ff8Text.Encode("two\nlines"));
        var parsed = MsdFile.Parse(msd.ToBytes());
        Assert.Equal(2, parsed.Count);
        Assert.Equal("two\nlines", parsed.GetText(1));
    }

    [Fact]
    public void Lzss_literal_output_decompresses()
    {
        byte[] data = Enumerable.Range(0, 1000).Select(i => (byte)(i * 7)).ToArray();
        Assert.Equal(data, Lzss.Decompress(Lzss.CompressLiteral(data), data.Length));
    }

    /// <summary>Checks the codec against real game data when the game is installed.</summary>
    [Fact]
    public void Real_field_text_round_trips_byte_for_byte()
    {
        string lang = Path.Combine(
            Environment.GetEnvironmentVariable("FF8_GAME_DIR")
                ?? @"C:\Program Files (x86)\Steam\steamapps\common\FINAL FANTASY VIII",
            "Data", "lang-en");
        if (!File.Exists(Path.Combine(lang, "field.fs"))) return; // no game here (e.g. CI)

        foreach (var map in new[] { "bghoke_1", "bghoke_2", "bgroom_1" })
        {
            var f = FieldText.Load(lang, map);
            for (int i = 0; i < f.Msd.Count; i++)
                Assert.Equal(f.Msd.RawStrings[i], Ff8Text.Encode(f.Msd.GetText(i)));
        }
    }
}

public class WarStateTests
{
    [Fact]
    public void Tick_is_deterministic()
    {
        var a = WarState.CreateCadetDayOne();
        var b = WarState.CreateCadetDayOne();
        for (int i = 0; i < 10; i++) { a.Tick(42); b.Tick(42); }
        Assert.Equal(a.Gardens, b.Gardens);
        Assert.Equal(10, a.Day);
    }
}
