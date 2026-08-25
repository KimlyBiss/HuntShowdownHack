using System;
using System.Collections.Generic;
using System.Globalization;

namespace HuntEspPrototype;

public sealed class AobPattern
{
    private readonly byte?[] bytes;

    private AobPattern(byte?[] bytes)
    {
        this.bytes = bytes;
    }

    public int Length => bytes.Length;

    public static AobPattern Parse(string pattern)
    {
        if (string.IsNullOrWhiteSpace(pattern))
            throw new ArgumentException("Empty AOB pattern.");

        string[] tokens =
            pattern.Split(
                ' ',
                StringSplitOptions.RemoveEmptyEntries);

        var result = new List<byte?>();

        foreach (string token in tokens)
        {
            if (token == "??" || token == "?")
            {
                result.Add(null);
                continue;
            }

            if (!byte.TryParse(
                    token,
                    NumberStyles.HexNumber,
                    CultureInfo.InvariantCulture,
                    out byte value))
            {
                throw new FormatException(
                    $"Invalid AOB token: {token}");
            }

            result.Add(value);
        }

        return new AobPattern(result.ToArray());
    }

    public int FindFirst(ReadOnlySpan<byte> data)
    {
        if (data.Length < bytes.Length)
            return -1;

        for (int i = 0; i <= data.Length - bytes.Length; i++)
        {
            bool match = true;

            for (int j = 0; j < bytes.Length; j++)
            {
                byte? expected = bytes[j];

                if (expected.HasValue &&
                    data[i + j] != expected.Value)
                {
                    match = false;
                    break;
                }
            }

            if (match)
                return i;
        }

        return -1;
    }
}