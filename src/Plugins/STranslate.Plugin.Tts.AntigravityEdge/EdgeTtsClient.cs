using System.Buffers.Binary;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.WebSockets;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;

namespace STranslate.Plugin.Tts.AntigravityEdge;

/// <summary>
/// Direct client for Microsoft Edge's official Read Aloud WebSocket TTS service.
/// </summary>
public sealed class EdgeTtsClient
{
    private const string TrustedClientToken = "6A5AA1D4EAFF4E9FB37E23D68491D6F4";
    private const string ChromiumFullVersion = "143.0.3650.75";
    private const string ChromiumMajorVersion = "143";
    private const string SecMsGecVersion = $"2-{ChromiumFullVersion}";
    private const string WssBaseUrl = "wss://speech.platform.bing.com/consumer/speech/synthesize/readaloud/edge/v1";
    private const string Origin = "chrome-extension://jdiccldimpdaibmpdkjnbmckianbfold";
    private const string UserAgent =
        $"Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/{ChromiumMajorVersion}.0.0.0 Safari/537.36 Edg/{ChromiumMajorVersion}.0.0.0";

    private const double WindowsEpochOffsetSeconds = 11644473600.0;
    private const long SecMsGecIntervalSeconds = 300;
    private const long TicksPerSecond = 10_000_000L;

    private static readonly uint[] Sha256Initial =
    [
        0x6A09E667u, 0xBB67AE85u, 0x3C6EF372u, 0xA54FF53Au,
        0x510E527Fu, 0x9B05688Cu, 0x1F83D9ABu, 0x5BE0CD19u
    ];

    private static readonly uint[] Sha256State =
    [
        0xFD9FBEA2u, 0x91243CE7u, 0xBE499094u, 0xCD2E1E0Au,
        0x6C006F49u, 0x04BD35ABu, 0xFEB0A7E4u, 0x03EFFBD2u
    ];

    private static readonly uint[] Sha256Schedule =
    [
        0xEB24BF9Eu, 0x1558691Fu, 0xA0C09EE2u, 0x0CFA32BAu,
        0xA622EE8Cu, 0xD1DD9491u, 0xC0DD25A0u, 0xF9E70AB6u,
        0xF0C31573u, 0x7058CE4Eu, 0x7188E606u, 0x00E5AB33u,
        0xD258B060u, 0x72766564u
    ];

    private static readonly uint[] Sha256RoundConstants =
    [
        0x428A2F98u, 0x71374491u, 0xB5C0FBCFu, 0xE9B5DBA5u, 0x3956C25Bu, 0x59F111F1u, 0x923F82A4u, 0xAB1C5ED5u,
        0xD807AA98u, 0x12835B01u, 0x243185BEu, 0x550C7DC3u, 0x72BE5D74u, 0x80DEB1FEu, 0x9BDC06A7u, 0xC19BF174u,
        0xE49B69C1u, 0xEFBE4786u, 0x0FC19DC6u, 0x240CA1CCu, 0x2DE92C6Fu, 0x4A7484AAu, 0x5CB0A9DCu, 0x76F988DAu,
        0x983E5152u, 0xA831C66Du, 0xB00327C8u, 0xBF597FC7u, 0xC6E00BF3u, 0xD5A79147u, 0x06CA6351u, 0x14292967u,
        0x27B70A85u, 0x2E1B2138u, 0x4D2C6DFCu, 0x53380D13u, 0x650A7354u, 0x766A0ABBu, 0x81C2C92Eu, 0x92722C85u,
        0xA2BFE8A1u, 0xA81A664Bu, 0xC24B8B70u, 0xC76C51A3u, 0xD192E819u, 0xD6990624u, 0xF40E3585u, 0x106AA070u,
        0x19A4C116u, 0x1E376C08u, 0x2748774Cu, 0x34B0BCB5u, 0x391C0CB3u, 0x4ED8AA4Au, 0x5B9CCA4Fu, 0x682E6FF3u,
        0x748F82EEu, 0x78A5636Fu, 0x84C87814u, 0x8CC70208u, 0x90BEFFFAu, 0xA4506CEBu, 0xBEF9A3F7u, 0xC67178F2u
    ];

    private const uint Sha256Adjustment = 0xC9DC06A7u;
    private const uint Sha256Sigma0Adjustment = 0x059C0B80u;
    private const uint Sha256Sigma1Adjustment = 0x000B92C0u;

    private static readonly uint[] Sha256BlockConstants = BuildSha256BlockConstants();

    private static readonly (uint Coefficient, uint Offset)[] Cs64Coefficients =
    [
        (0xE82E91B1u, 0xB32700D0u),
        (0x44DE24C6u, 0x88DFF51Du),
        (0x3BEB65BCu, 0x29514038u),
        (0xC89C5933u, 0xB328CBDFu),
        (0x8D1EC211u, 0xD405B4D5u),
        (0x314EF5D5u, 0x26E55F3Cu),
        (0xE92491B1u, 0x607801C6u),
        (0xF0A5B9D5u, 0x82B2C1FBu),
        (0x06064CF3u, 0xFA51A3DAu),
        (0xDA79FA60u, 0x207CC464u),
        (0xBED20560u, 0x3C3C74F3u),
        (0x89F9C9F8u, 0xD2D14B61u),
        (0x35FA38C6u, 0xBB04A2C1u),
        (0xCB49E3C6u, 0xC5626167u)
    ];

    private const uint Cs64Factor = 0x82893933u;
    private const uint Cs64Adjustment0 = 0xF2F90B1Au;
    private const uint Cs64Adjustment1 = 0x0B1A0000u;

    private static double _clockSkewSeconds;

    private static uint[] BuildSha256BlockConstants()
    {
        var result = (uint[])Sha256RoundConstants.Clone();
        result[14] = Sha256Adjustment;
        return result;
    }

    /// <summary>
    /// Extracts the BCP-47 language tag (e.g. "en-US", "en-GB") from a voice name such as "en-US-AriaNeural".
    /// </summary>
    public static string ExtractLanguageFromVoice(string? voice)
    {
        if (string.IsNullOrWhiteSpace(voice))
            return "en-US";

        var parts = voice.Trim().Split('-', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length >= 2 && !string.IsNullOrWhiteSpace(parts[0]) && !string.IsNullOrWhiteSpace(parts[1]))
            return $"{parts[0]}-{parts[1]}";

        return "en-US";
    }

    /// <summary>
    /// Generates the Sec-MS-GEC v2 token required by Microsoft's Edge Read Aloud endpoint.
    /// </summary>
    public static string GenerateSecMsGec(double clockSkewSeconds = 0)
    {
        var unixSec = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0 + clockSkewSeconds;
        return GenerateSecMsGecForUnixTimestamp(unixSec);
    }

    /// <summary>
    /// Generates the Sec-MS-GEC v2 token for a specific Unix timestamp (seconds).
    /// </summary>
    public static string GenerateSecMsGecForUnixTimestamp(double unixTimestamp)
    {
        var winSec = (long)Math.Floor(unixTimestamp + WindowsEpochOffsetSeconds);
        winSec -= winSec % SecMsGecIntervalSeconds;
        var ticks100ns = winSec * TicksPerSecond;

        var payload = Encoding.ASCII.GetBytes($"{ticks100ns}{TrustedClientToken}");
        return ComputeTokenV2(payload);
    }

    /// <summary>
    /// Builds an SSML payload with dynamic xml:lang, sanitized text, speed rate, and pitch.
    /// </summary>
    public static string BuildSsml(string text, string voice, double speed, int pitch)
    {
        var normalizedVoice = string.IsNullOrWhiteSpace(voice) ? "en-US-AriaNeural" : voice.Trim();
        var lang = ExtractLanguageFromVoice(normalizedVoice);

        var clampedSpeed = Math.Clamp(speed, 0.5, 2.0);
        var ratePercent = (int)Math.Round((clampedSpeed - 1.0) * 100.0);
        var rateStr = ratePercent >= 0 ? $"+{ratePercent}%" : $"{ratePercent}%";

        var clampedPitch = Math.Clamp(pitch, -50, 50);
        var pitchStr = clampedPitch >= 0 ? $"+{clampedPitch}Hz" : $"{clampedPitch}Hz";

        var escapedVoice = EscapeXml(normalizedVoice);
        var escapedText = EscapeXml(StripInvalidXmlChars(text));

        return $"<speak version='1.0' xmlns='http://www.w3.org/2001/10/synthesis' xml:lang='{lang}'>" +
               $"<voice name='{escapedVoice}'>" +
               $"<prosody pitch='{pitchStr}' rate='{rateStr}' volume='+0%'>{escapedText}</prosody>" +
               "</voice></speak>";
    }

    /// <summary>
    /// Connects to Microsoft's Edge Read Aloud WebSocket API and returns synthesized MP3 bytes.
    /// </summary>
    public async Task<byte[]> SynthesizeAsync(
        string text,
        string voice,
        double speed,
        int pitch,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);

        var normalizedVoice = string.IsNullOrWhiteSpace(voice) ? "en-US-AriaNeural" : voice.Trim();
        var ssml = BuildSsml(text, normalizedVoice, speed, pitch);

        for (var attempt = 0; attempt < 2; attempt++)
        {
            using var ws = CreateWebSocket();
            var connectionId = Guid.NewGuid().ToString("N");
            var secMsGec = GenerateSecMsGec(Volatile.Read(ref _clockSkewSeconds));
            var uri = new Uri(
                $"{WssBaseUrl}?TrustedClientToken={TrustedClientToken}&ConnectionId={connectionId}" +
                $"&Sec-MS-GEC={secMsGec}&Sec-MS-GEC-Version={SecMsGecVersion}");

            try
            {
                await ws.ConnectAsync(uri, cancellationToken).ConfigureAwait(false);
            }
            catch (WebSocketException) when (attempt == 0 && ws.HttpStatusCode == HttpStatusCode.Forbidden)
            {
                if (TryUpdateClockSkewFromHeaders(ws.HttpResponseHeaders))
                    continue;

                throw;
            }

            await SendSynthesisRequestsAsync(ws, connectionId, ssml, cancellationToken).ConfigureAwait(false);
            var audioBytes = await ReceiveAudioAsync(ws, cancellationToken).ConfigureAwait(false);
            await CloseGracefullyAsync(ws).ConfigureAwait(false);

            if (audioBytes.Length == 0)
                throw new InvalidOperationException("Microsoft Edge TTS returned empty audio data.");

            return audioBytes;
        }

        throw new InvalidOperationException("Failed to synthesize speech via Microsoft Edge TTS.");
    }

    private static string ComputeTokenV2(byte[] data)
    {
        var digest = ComputeSha256TokenDigest(data);
        var (cs64Low, cs64High) = ComputeCs64Digest(data, digest);

        Span<byte> cs64Bytes = stackalloc byte[8];
        BinaryPrimitives.WriteUInt32LittleEndian(cs64Bytes[..4], cs64Low);
        BinaryPrimitives.WriteUInt32LittleEndian(cs64Bytes[4..], cs64High);

        return $"{Convert.ToHexString(cs64Bytes)}-{Convert.ToHexString(digest)}";
    }

    private static uint Sigma0(uint value)
        => unchecked(BitOperations.RotateRight(value, 7) ^ BitOperations.RotateRight(value, 18) ^ (value >> 3));

    private static uint Sigma1(uint value)
        => unchecked(BitOperations.RotateRight(value, 17) ^ BitOperations.RotateRight(value, 19) ^ (value >> 10));

    private static uint ReadBigEndianPartial3(ReadOnlySpan<byte> bytes)
        => ((uint)bytes[0] << 16) | ((uint)bytes[1] << 8) | bytes[2];

    private static uint[] ComputeSha256TokenInit(ReadOnlySpan<byte> prefix7)
    {
        unchecked
        {
            var words = new uint[64];
            words[14] = ReadBigEndianPartial3(prefix7[..3]);
            words[15] = BinaryPrimitives.ReadUInt32BigEndian(prefix7.Slice(3, 4));

            for (var index = 16; index < 30; index++)
            {
                var value = Sha256Schedule[index - 16];
                if (index - 2 >= 14)
                {
                    var s1 = Sigma1(words[index - 2]);
                    value += index == 16 ? (s1 ^ Sha256Sigma1Adjustment) : s1;
                }
                if (index - 7 >= 14)
                {
                    value += words[index - 7];
                }
                if (index - 15 >= 14)
                {
                    var s0 = Sigma0(words[index - 15]);
                    value += index == 29 ? (s0 ^ Sha256Sigma0Adjustment) : s0;
                }
                words[index] = value;
            }

            words[30] = Sigma1(words[28])
                        + words[23]
                        + Sigma0(words[15])
                        + words[14]
                        + Sha256Adjustment
                        - Sha256RoundConstants[14];

            ExpandSha256Schedule(words, 31);

            var working = (uint[])Sha256State.Clone();
            RunSha256Rounds(working, words, 14);

            var result = new uint[8];
            for (var i = 0; i < 8; i++)
                result[i] = Sha256Initial[i] + working[i];
            return result;
        }
    }

    private static void ExpandSha256Schedule(uint[] words, int firstWord = 16)
    {
        unchecked
        {
            for (var index = firstWord; index < 64; index++)
            {
                words[index] = Sigma1(words[index - 2])
                               + words[index - 7]
                               + Sigma0(words[index - 15])
                               + words[index - 16];
            }
        }
    }

    private static void RunSha256Rounds(uint[] state, uint[] words, int firstRound = 0)
    {
        unchecked
        {
            var a = state[0];
            var b = state[1];
            var c = state[2];
            var d = state[3];
            var e = state[4];
            var f = state[5];
            var g = state[6];
            var h = state[7];
            var constants = firstRound == 14 ? Sha256BlockConstants : Sha256RoundConstants;

            for (var index = firstRound; index < 64; index++)
            {
                var bigSigma1 = BitOperations.RotateRight(e, 6) ^ BitOperations.RotateRight(e, 11) ^ BitOperations.RotateRight(e, 25);
                var ch = g ^ (e & (f ^ g));
                var t1 = h + bigSigma1 + ch + constants[index] + words[index];
                var bigSigma0 = BitOperations.RotateRight(a, 2) ^ BitOperations.RotateRight(a, 13) ^ BitOperations.RotateRight(a, 22);
                var maj = (a & b) | (c & (a | b));
                var t2 = bigSigma0 + maj;

                h = g;
                g = f;
                f = e;
                e = d + t1;
                d = c;
                c = b;
                b = a;
                a = t1 + t2;
            }

            state[0] = a;
            state[1] = b;
            state[2] = c;
            state[3] = d;
            state[4] = e;
            state[5] = f;
            state[6] = g;
            state[7] = h;
        }
    }

    private static byte[] ComputeSha256TokenDigest(ReadOnlySpan<byte> data)
    {
        if (data.Length < 7)
            throw new ArgumentException("Token payload must contain at least seven bytes.", nameof(data));

        unchecked
        {
            var totalLength = 57 + data.Length;
            var zeroPadCount = (55 - totalLength) & 63;
            var tailLen = data.Length - 7;
            var paddedLength = tailLen + 1 + zeroPadCount + 8;

            var padded = new byte[paddedLength];
            data[7..].CopyTo(padded);
            padded[tailLen] = 0x80;
            BinaryPrimitives.WriteUInt64BigEndian(padded.AsSpan(paddedLength - 8), (ulong)totalLength * 8UL);

            var state = ComputeSha256TokenInit(data[..7]);
            var words = new uint[64];
            var working = new uint[8];

            for (var offset = 0; offset < padded.Length; offset += 64)
            {
                for (var i = 0; i < 16; i++)
                    words[i] = BinaryPrimitives.ReadUInt32BigEndian(padded.AsSpan(offset + i * 4, 4));

                ExpandSha256Schedule(words, 16);
                state.CopyTo(working, 0);
                RunSha256Rounds(working, words, 0);

                for (var i = 0; i < 8; i++)
                    state[i] += working[i];
            }

            var digest = new byte[32];
            for (var i = 0; i < 8; i++)
                BinaryPrimitives.WriteUInt32BigEndian(digest.AsSpan(i * 4, 4), state[i]);
            return digest;
        }
    }

    private static List<uint> WordsLe4EvenWithLeadingZero(ReadOnlySpan<byte> data)
    {
        var rawLen = 1 + data.Length;
        var padBytes = (-rawLen) & 3;
        var buf = new byte[rawLen + padBytes];
        buf[0] = 0;
        data.CopyTo(buf.AsSpan(1));

        var wordCount = buf.Length / 4;
        var words = new List<uint>(wordCount + (wordCount & 1));
        for (var i = 0; i < wordCount; i++)
            words.Add(BinaryPrimitives.ReadUInt32LittleEndian(buf.AsSpan(i * 4, 4)));

        if ((words.Count & 1) != 0)
            words.Add(0u);

        return words;
    }

    private static (uint Low, uint High) ComputeCs64Digest(ReadOnlySpan<byte> data, ReadOnlySpan<byte> digest)
    {
        unchecked
        {
            var keyA = BinaryPrimitives.ReadUInt32LittleEndian(digest[..4]) | 1u;
            var keyB = BinaryPrimitives.ReadUInt32LittleEndian(digest.Slice(4, 4)) | 1u;
            var factorA = keyA * Cs64Factor;
            var factorB = keyB * Cs64Factor;

            var words = WordsLe4EvenWithLeadingZero(data);
            var terms = new List<uint>(Cs64Coefficients.Length + words.Count);
            var offsets = new List<uint>(Cs64Coefficients.Length + words.Count);

            for (var i = 0; i < Cs64Coefficients.Length; i++)
            {
                var (coef, offset) = Cs64Coefficients[i];
                terms.Add(coef * ((i & 1) == 0 ? factorA : factorB));
                offsets.Add(offset);
            }

            for (var i = 0; i < words.Count; i++)
            {
                var word = words[i];
                var isEven = (i & 1) == 0;
                var term = word * (isEven ? keyA : keyB);
                var offset = BitOperations.RotateLeft(word, 16) * (isEven ? 0xEF0569FBu : 0xC31713DBu);
                if (i == 0)
                {
                    term += Cs64Adjustment0 * factorA;
                    offset += Cs64Adjustment1;
                }
                terms.Add(term);
                offsets.Add(offset);
            }

            uint swapAcc = 0, swapLast = 0, state = 0, acc = 0;
            for (var i = 0; i < terms.Count; i += 2)
            {
                var x = terms[i];
                var y = terms[i + 1];

                var t = BitOperations.RotateLeft(offsets[i] + x, 16);
                var q = t * 0x76F50F34u;
                swapAcc += BitOperations.RotateLeft(q, 16) * 0xC3EFEA97u + q;

                t = BitOperations.RotateLeft(offsets[i + 1] + y, 16);
                q = t * 0x1881CE3Cu;
                swapLast = BitOperations.RotateLeft(q, 16) * 0x35BD1EC9u + q;
                swapAcc += swapLast;

                state = state * keyA + x;
                state = BitOperations.RotateLeft(state, 16) * 0xCF98B111u;
                state = BitOperations.RotateLeft(state, 16) * 0x87085B9Fu;
                state = BitOperations.RotateLeft(state, 16) * 0x12CEB96Du;
                state = BitOperations.RotateLeft(state, 16) * 0x257E1D83u;
                acc += state;

                t = state * keyB + y;
                t = BitOperations.RotateLeft(t, 16) * 0xA27416F5u;
                t = BitOperations.RotateLeft(t, 16) * 0xD38396FFu;
                state = BitOperations.RotateLeft(BitOperations.RotateLeft(t, 16) * 0x7C932B89u, 16) * 0xBFA49F69u;
                acc += state;
            }

            return (swapLast ^ state, swapAcc ^ acc);
        }
    }

    private static ClientWebSocket CreateWebSocket()
    {
        var ws = new ClientWebSocket();
        ws.Options.CollectHttpResponseDetails = true;
        ws.Options.SetRequestHeader("Pragma", "no-cache");
        ws.Options.SetRequestHeader("Cache-Control", "no-cache");
        ws.Options.SetRequestHeader("Origin", Origin);
        ws.Options.SetRequestHeader("User-Agent", UserAgent);
        ws.Options.SetRequestHeader("Accept-Encoding", "gzip, deflate, br, zstd");
        ws.Options.SetRequestHeader("Accept-Language", "en-US,en;q=0.9");
        ws.Options.SetRequestHeader("Cookie", $"muid={GenerateMuid()};");
        return ws;
    }

    private static bool TryUpdateClockSkewFromHeaders(IReadOnlyDictionary<string, IEnumerable<string>>? headers)
    {
        if (headers == null)
            return false;

        foreach (var pair in headers)
        {
            if (!pair.Key.Equals("Date", StringComparison.OrdinalIgnoreCase))
                continue;

            var dateHeader = pair.Value.FirstOrDefault();
            if (DateTimeOffset.TryParse(
                    dateHeader,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                    out var serverUtc))
            {
                Volatile.Write(ref _clockSkewSeconds, (serverUtc - DateTimeOffset.UtcNow).TotalSeconds);
                return true;
            }
        }

        return false;
    }

    private static async Task SendSynthesisRequestsAsync(
        ClientWebSocket ws,
        string requestId,
        string ssml,
        CancellationToken cancellationToken)
    {
        var timestamp = FormatEdgeTimestamp(DateTimeOffset.UtcNow);
        var configMessage =
            $"X-Timestamp:{timestamp}\r\n" +
            "Content-Type:application/json; charset=utf-8\r\n" +
            "Path:speech.config\r\n\r\n" +
            "{\"context\":{\"synthesis\":{\"audio\":{\"metadataoptions\":{\"sentenceBoundaryEnabled\":\"false\",\"wordBoundaryEnabled\":\"false\"},\"outputFormat\":\"audio-24khz-48kbitrate-mono-mp3\"}}}}";

        await SendTextAsync(ws, configMessage, cancellationToken).ConfigureAwait(false);

        var ssmlMessage =
            $"X-RequestId:{requestId}\r\n" +
            "Content-Type:application/ssml+xml\r\n" +
            $"X-Timestamp:{timestamp}\r\n" +
            "Path:ssml\r\n\r\n" +
            ssml;

        await SendTextAsync(ws, ssmlMessage, cancellationToken).ConfigureAwait(false);
    }

    private static Task SendTextAsync(ClientWebSocket ws, string message, CancellationToken cancellationToken)
    {
        var bytes = Encoding.UTF8.GetBytes(message);
        return ws.SendAsync(bytes, WebSocketMessageType.Text, endOfMessage: true, cancellationToken);
    }

    private static async Task<byte[]> ReceiveAudioAsync(ClientWebSocket ws, CancellationToken cancellationToken)
    {
        using var audioStream = new MemoryStream();
        using var frameStream = new MemoryStream();
        var buffer = new byte[16 * 1024];

        while (!cancellationToken.IsCancellationRequested)
        {
            frameStream.SetLength(0);
            WebSocketReceiveResult result;
            do
            {
                result = await ws.ReceiveAsync(buffer, cancellationToken).ConfigureAwait(false);
                if (result.MessageType == WebSocketMessageType.Close)
                    return audioStream.ToArray();

                if (result.Count > 0)
                    frameStream.Write(buffer, 0, result.Count);
            }
            while (!result.EndOfMessage);

            if (result.MessageType == WebSocketMessageType.Text)
            {
                var messageText = Encoding.UTF8.GetString(frameStream.GetBuffer(), 0, (int)frameStream.Length);
                if (messageText.Contains("Path:turn.end", StringComparison.Ordinal))
                    break;
            }
            else if (result.MessageType == WebSocketMessageType.Binary)
            {
                var frameLength = (int)frameStream.Length;
                if (frameLength < 2)
                    continue;

                var frameBytes = frameStream.GetBuffer();
                var headerLength = BinaryPrimitives.ReadUInt16BigEndian(frameBytes.AsSpan(0, 2));
                var audioOffset = 2 + headerLength;
                if (audioOffset > frameLength)
                    continue;

                var header = Encoding.UTF8.GetString(frameBytes, 2, headerLength);
                if (header.Contains("Path:audio", StringComparison.Ordinal) && frameLength > audioOffset)
                {
                    audioStream.Write(frameBytes, audioOffset, frameLength - audioOffset);
                }
            }
        }

        return audioStream.ToArray();
    }

    private static async Task CloseGracefullyAsync(ClientWebSocket ws)
    {
        if (ws.State != WebSocketState.Open && ws.State != WebSocketState.CloseReceived)
            return;

        try
        {
            using var timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(2));
            await ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "Done", timeoutCts.Token).ConfigureAwait(false);
        }
        catch
        {
            // Ignore close handshake errors once audio has already been received.
        }
    }

    private static string FormatEdgeTimestamp(DateTimeOffset utcNow)
        => utcNow.ToString("ddd MMM dd yyyy HH:mm:ss 'GMT+0000 (Coordinated Universal Time)'", CultureInfo.InvariantCulture);

    private static string GenerateMuid()
        => Convert.ToHexString(RandomNumberGenerator.GetBytes(16));

    private static string StripInvalidXmlChars(string input)
    {
        var sb = new StringBuilder(input.Length);
        foreach (var ch in input)
        {
            if (ch >= 0x20 || ch is '\t' or '\n' or '\r')
                sb.Append(ch);
            else
                sb.Append(' ');
        }
        return sb.ToString();
    }

    private static string EscapeXml(string input)
    {
        return input
            .Replace("&", "&amp;", StringComparison.Ordinal)
            .Replace("<", "&lt;", StringComparison.Ordinal)
            .Replace(">", "&gt;", StringComparison.Ordinal)
            .Replace("\"", "&quot;", StringComparison.Ordinal)
            .Replace("'", "&apos;", StringComparison.Ordinal);
    }
}
