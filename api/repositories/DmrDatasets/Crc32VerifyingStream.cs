using System.IO.Hashing;

namespace api.Repositories.DmrDatasets;

/// <summary>
/// Read-only pass-through over a zip entry that checks the entry's CRC-32 and length when the end is reached, and
/// throws <see cref="InvalidDataException"/> on a mismatch. .NET does not verify zip CRCs when reading an entry, so
/// without this a damaged or wrongly resumed download could be imported with silently wrong values.
/// </summary>
internal sealed class Crc32VerifyingStream(Stream inner, uint expectedCrc32, long expectedLength) : Stream
{
    private readonly Crc32 _crc32 = new();
    private long _bytesRead;
    private bool _checked;
    private string? _mismatch;

    public override bool CanRead => true;
    public override bool CanSeek => false;
    public override bool CanWrite => false;
    public override long Length => throw new NotSupportedException();

    public override long Position
    {
        get => _bytesRead;
        set => throw new NotSupportedException();
    }

    public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));

    public override int Read(Span<byte> buffer)
    {
        var read = inner.Read(buffer);
        if (read > 0)
        {
            _crc32.Append(buffer[..read]);
            _bytesRead += read;
        }
        else if (buffer.Length > 0)
        {
            Verify();
        }

        return read;
    }

    /// <summary>Reads whatever is left and verifies. Needed because a reader may stop before asking for more data.</summary>
    public void ReadToEndAndVerify()
    {
        CopyTo(Null);
        Verify();
    }

    /// <summary>Throws every time once a mismatch is found, so a caller that swallowed the first exception (the parser
    /// skipping a record) still can't finish without it.</summary>
    private void Verify()
    {
        if (!_checked)
        {
            _checked = true;
            var actual = _crc32.GetCurrentHashAsUInt32();
            if (_bytesRead != expectedLength || actual != expectedCrc32)
            {
                _mismatch = $"The zip entry is damaged: expected {expectedLength} bytes with CRC-32 {expectedCrc32:X8}, " +
                    $"read {_bytesRead} bytes with CRC-32 {actual:X8}.";
            }
        }

        if (_mismatch is not null)
            throw new InvalidDataException(_mismatch);
    }

    public override void Flush()
    {
    }

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            inner.Dispose();
        base.Dispose(disposing);
    }
}
