using System.Buffers.Binary;

public class MagicTokenValidation
{
    public static void ValidateFooterSafety()
    {
        byte[] magicFooter = new byte[] { 0xC0, 0xFF, 0xEE, 0xB0, 0x0B, 0x1E };
        var footerLength = magicFooter.Length;
        var paddingMax = 16;

        for (int i = 0; i <= 1000; i++)
        {
            byte[] recordBytes = new byte[4];
            BinaryPrimitives.WriteInt32BigEndian(recordBytes, i);

            byte[] combined = new byte[4 + footerLength];
            Array.Copy(recordBytes, 0, combined, 0, 4); // record
            Array.Copy(magicFooter, 0, combined, 4, footerLength); // magic

            for (int offset = 0; offset < combined.Length - footerLength; offset++)
            {
                bool match = true;
                for (int j = 0; j < footerLength; j++)
                {
                    if (combined[offset + j] != magicFooter[j])
                    {
                        match = false;
                        break;
                    }
                }

                if (match)
                {
                    Console.WriteLine($"Collision found for value {i} with padding at offset {offset}");
                    return;
                }
            }
        }

        Console.WriteLine("No collision found. Magic footer is safe.");
    }
}
